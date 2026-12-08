using ImageMagick;
using miCompressor.core;
using System.Text;

namespace miCompressor.IntegrationTests;

/// <summary>
/// Dev-only: checks the app's APNG decoder and writer against two independent decoders, ffmpeg and Pillow,
/// on a corpus of real and conformance-test APNGs. Our frames must match every reference that can read the file.
/// Runs only when MIC_FFMPEG (ffmpeg.exe), MIC_PILLOW (a python.exe with Pillow) and MIC_APNG_CORPUS
/// (folder with conformance/, browser-tests/, real/) are set. MIC_ORACLE_REPORT, if set, receives a per-file report.
/// </summary>
[Collection("Image compression")]
public class ApngOracleTests
{
    private static readonly string? Ffmpeg = Environment.GetEnvironmentVariable("MIC_FFMPEG");
    private static readonly string? Pillow = Environment.GetEnvironmentVariable("MIC_PILLOW");
    private static readonly string? CorpusDir = Environment.GetEnvironmentVariable("MIC_APNG_CORPUS");
    private static readonly string? ReportPath = Environment.GetEnvironmentVariable("MIC_ORACLE_REPORT");

    [Fact]
    public void DecoderAndWriter_MatchReferenceDecoders_OnTheCorpus()
    {
        if (string.IsNullOrEmpty(Ffmpeg) || string.IsNullOrEmpty(Pillow) || string.IsNullOrEmpty(CorpusDir))
            return;

        // Conformance cases: file -> (valid or invalid, what a viewer should show).
        var cases = File.ReadAllLines(Path.Combine(CorpusDir, "conformance", "cases.tsv"))
            .Select(line => line.Split('	'))
            .ToDictionary(p => p[0], p => (Valid: p[1] == "valid", Expect: p.Length > 3 ? p[3] : ""));
        using var solidGreen = new MagickImage(Path.Combine(CorpusDir, "conformance", "000.png"), MagickFormat.Png);

        var report = new StringBuilder();
        var failures = new List<string>();
        foreach (string set in new[] { "conformance", "browser-tests", "real" })
        {
            foreach (string path in Directory.GetFiles(Path.Combine(CorpusDir, set), "*.png").OrderBy(f => f, StringComparer.Ordinal))
            {
                string name = $"{set}/{Path.GetFileName(path)}";
                (bool Valid, string Expect)? conformance = set == "conformance" && cases.TryGetValue(Path.GetFileName(path), out var c) ? c : null;
                if (set == "conformance" && conformance == null)
                    continue; // page decoration, not a test case

                string line = Check(path, conformance, solidGreen, out string? failure);
                report.AppendLine($"{name}: {line}");
                if (failure != null)
                    failures.Add($"{name}: {failure}");
            }
        }

        if (!string.IsNullOrEmpty(ReportPath))
            File.WriteAllText(ReportPath, report.ToString());
        Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
    }

    private static string Check(string path, (bool Valid, string Expect)? conformance, MagickImage solidGreen, out string? failure)
    {
        failure = null;
        MagickImageCollection ours;
        try
        {
            ours = ApngDecoder.Read(path);
        }
        catch (InvalidDataException ex)
        {
            if (conformance?.Valid == true)
                failure = "valid file rejected: " + ex.Message;
            return "rejected (" + ex.Message + ")";
        }

        using (ours)
        {
            string? dump = Environment.GetEnvironmentVariable("MIC_ORACLE_DUMP");
            if (!string.IsNullOrEmpty(dump))
            {
                string dir = Path.Combine(dump, Path.GetFileNameWithoutExtension(path));
                Directory.CreateDirectory(dir);
                for (int i = 0; i < ours.Count; i++)
                    ours[i].Write(Path.Combine(dir, $"{i:00}.png"), MagickFormat.Png32);
            }

            // Without acTL a PNG isn't animated, so it is read as the still image it is.
            if (conformance?.Valid == false && ApngChunkInfo.Read(path).Plays != null)
            {
                failure = $"invalid file accepted ({ours.Count} frames)";
                return failure;
            }

            // Conformance tests that end on a known picture.
            string expect = conformance?.Expect ?? "";
            bool knownResult = false;
            if (expect.StartsWith("This should be solid green"))
            {
                knownResult = true;
                if (MaxDifference(ours[^1], solidGreen) > Tolerance)
                    failure = "last frame isn't solid green";
            }
            if (expect.StartsWith("This should be dark blue"))
            {
                knownResult = true;
                using var darkBlue = new MagickImage(new MagickColor(0, 0, 128), ours[^1].Width, ours[^1].Height);
                if (MaxDifference(ours[^1], darkBlue) > Tolerance || ours[^1].GetPixels().ToByteArray(PixelMapping.RGBA)!.Where((_, i) => i % 4 == 3).Any(a => a != 255))
                    failure = "last frame isn't opaque dark blue";
            }
            if (expect.StartsWith("This should be transparent"))
            {
                knownResult = true;
                if (ours[^1].GetPixels().ToByteArray(PixelMapping.RGBA)!.Where((_, i) => i % 4 == 3).Any(a => a != 0))
                    failure = "last frame isn't transparent";
            }

            // Reference decoders have bugs of their own (ffmpeg can't read some valid files, Pillow mis-blends some),
            // so our frames must match at least one of them; disagreements stay in the report.
            var results = new List<string>();
            var mismatches = new List<string>();
            int readers = 0;
            foreach (var (label, decode) in References)
            {
                try
                {
                    var reference = decode(path);
                    try
                    {
                        readers++;
                        results.Add($"{label}: {Compare(ours, reference, out string? mismatch)}");
                        if (mismatch != null)
                            mismatches.Add($"{label}: {mismatch}");
                    }
                    finally { reference.ForEach(f => f.Dispose()); }
                }
                catch (InvalidOperationException ex)
                {
                    results.Add($"{label} can't read it ({ex.Message})");
                }
            }
            // The conformance suite's expected picture decides where it applies; elsewhere a reference must agree.
            if (!knownResult && readers == 0)
                failure ??= "no reference decoder can read it, so the result is unverified";
            else if (!knownResult && mismatches.Count == readers)
                failure ??= "differs from every reference: " + string.Join("; ", mismatches);

            string written = Path.Combine(Path.GetTempPath(), "mic-apng-oracle-" + Guid.NewGuid().ToString("N") + ".png");
            try
            {
                using (var copy = (MagickImageCollection)ours.Clone())
                    ApngWriter.Write(copy, written);
                foreach (var (label, decode) in References)
                {
                    var rewritten = decode(written);
                    try
                    {
                        Compare(ours, rewritten, out string? writerMismatch);
                        failure ??= writerMismatch == null ? null : $"written APNG differs in {label}: {writerMismatch}";
                    }
                    finally { rewritten.ForEach(f => f.Dispose()); }
                }
            }
            finally { File.Delete(written); }

            return $"{ours.Count} frames; " + string.Join("; ", results);
        }
    }

    /// <summary>
    /// Dev-only, on an ApngWorkflowSnapshot output folder (MIC_SNAPSHOT_OUT) and its corpus (MIC_APNG_CORPUS): for every
    /// input, the PNG output and the lossless JPEG XL output must show the input's animation. APNGOptimizer joins identical
    /// frames, so animations are compared as timelines of distinct pictures with their durations.
    /// </summary>
    [Fact]
    public void SnapshotOutputs_ShowTheInputsAnimation()
    {
        string? snapshot = Environment.GetEnvironmentVariable("MIC_SNAPSHOT_OUT");
        if (string.IsNullOrEmpty(snapshot) || string.IsNullOrEmpty(CorpusDir) || !Directory.Exists(Path.Combine(snapshot, "outputs")))
            return;

        var failures = new List<string>();
        int compared = 0;
        foreach (string setDir in Directory.GetDirectories(Path.Combine(snapshot, "outputs")))
        {
            foreach (string inputDir in Directory.GetDirectories(setDir))
            {
                string input = Path.Combine(CorpusDir, Path.GetFileName(setDir), Path.GetFileName(inputDir));
                if (!File.Exists(input))
                    continue; // still images (PngSuite) aren't animations
                string name = Path.GetRelativePath(Path.Combine(snapshot, "outputs"), inputDir);

                MagickImageCollection inputFrames;
                try
                {
                    inputFrames = Decode(input);
                }
                catch (InvalidDataException)
                {
                    continue; // a broken APNG has no output to compare; the reference test covers it
                }
                using var disposeInput = inputFrames;
                var expected = Timeline(inputFrames);
                foreach (string variant in new[] { "png", "keep", "jxl100" })
                {
                    string dir = Path.Combine(inputDir, variant);
                    string? output = Directory.Exists(dir) ? Directory.GetFiles(dir).FirstOrDefault() : null;
                    if (output == null)
                        continue;
                    bool isPng = output.EndsWith(".png", StringComparison.OrdinalIgnoreCase);
                    if (variant == "keep" && !isPng)
                        continue;
                    if (variant == "jxl100" && Path.GetExtension(input) is ".tiff" or ".tif") // keeps only the last page: BACKLOG item 4
                        continue;

                    compared++;
                    using var outputFrames = Decode(output);
                    string? difference = Difference(expected, Timeline(outputFrames));
                    if (difference != null)
                        failures.Add($"{name} {variant}: {difference}");
                }
            }
        }

        Assert.True(compared > 0, "no outputs to compare");
        Assert.True(failures.Count == 0, $"{failures.Count} of {compared} outputs differ from their input:{Environment.NewLine}" + string.Join(Environment.NewLine, failures));
    }

    // Each frame as shown: APNG through the app's decoder (checked against the references above), others through Magick.
    private static MagickImageCollection Decode(string path)
    {
        if (path.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
            return ApngDecoder.Read(path);
        var frames = new MagickImageCollection(path);
        frames[0].Alpha(AlphaAction.Set); // else Coalesce turns later transparent areas black (BACKLOG item 12)
        frames.Coalesce();
        return frames;
    }

    private static string? Difference(List<(IMagickImage<byte> Frame, double Ms)> expected, List<(IMagickImage<byte> Frame, double Ms)> actual)
    {
        if (expected.Count != actual.Count)
            return $"{actual.Count} distinct pictures, input has {expected.Count}";
        for (int i = 0; i < expected.Count; i++)
        {
            int pixels = MaxDifference(expected[i].Frame, actual[i].Frame);
            bool timed = expected.Count > 1;
            if (pixels > Tolerance || timed && Math.Abs(expected[i].Ms - actual[i].Ms) > 10)
                return $"picture {i}: pixels differ by up to {pixels}, duration {actual[i].Ms} ms, input {expected[i].Ms} ms";
        }
        return null;
    }

    // Consecutive frames that look the same are one picture shown for their total duration.
    // Frames shown for 0 ms are left out: JPEG XL merges them into the next frame, and viewers skip them.
    private static List<(IMagickImage<byte> Frame, double Ms)> Timeline(MagickImageCollection frames)
    {
        var timeline = new List<(IMagickImage<byte> Frame, double Ms)>();
        foreach (var frame in frames)
        {
            double ms = frame.AnimationTicksPerSecond == 0 ? 0 : frame.AnimationDelay * 1000.0 / frame.AnimationTicksPerSecond;
            if (ms == 0 && frames.Count > 1 && frame != frames[^1])
                continue;
            if (timeline.Count > 0 && MaxDifference(timeline[^1].Frame, frame) <= Tolerance)
                timeline[^1] = (timeline[^1].Frame, timeline[^1].Ms + ms);
            else
                timeline.Add((frame, ms));
        }
        return timeline;
    }

    private static IEnumerable<(string Label, Func<string, List<MagickImage>> Decode)> References =>
    [
        ("ffmpeg", path => FfmpegReference.Decode(Ffmpeg!, path)),
        ("Pillow", path => PillowReference.Decode(Pillow!, path)),
    ];

    // Blending semi-transparent pixels and reducing 16-bit to 8-bit round differently between decoders.
    private const int Tolerance = 2;

    private static string Compare(MagickImageCollection ours, List<MagickImage> reference, out string? mismatch)
    {
        mismatch = null;
        if (ours.Count != reference.Count)
        {
            mismatch = $"{ours.Count} frames vs {reference.Count}";
            return mismatch;
        }
        int worst = 0;
        for (int i = 0; i < ours.Count; i++)
        {
            int difference = MaxDifference(ours[i], reference[i]);
            worst = Math.Max(worst, difference);
            if (difference > Tolerance && mismatch == null)
                mismatch = $"frame {i} differs by up to {difference}";
        }
        return $"max difference {worst}";
    }

    private static int MaxDifference(IMagickImage<byte> a, IMagickImage<byte> b)
    {
        if (a.Width != b.Width || a.Height != b.Height)
            return 255;
        byte[] pa = Visible(a), pb = Visible(b);
        int max = 0;
        for (int i = 0; i < pa.Length; i++)
            max = Math.Max(max, Math.Abs(pa[i] - pb[i]));
        return max;
    }

    private static byte[] Visible(IMagickImage<byte> frame)
    {
        using var copy = frame.Clone();
        copy.BackgroundColor = MagickColors.Magenta;
        copy.Alpha(AlphaAction.Remove);
        return copy.GetPixels().ToByteArray(PixelMapping.RGB)!;
    }
}
