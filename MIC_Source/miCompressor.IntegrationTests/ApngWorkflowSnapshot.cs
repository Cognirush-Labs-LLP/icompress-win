using ImageMagick;
using ImageMagick.Drawing;
using miCompressor.core;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace miCompressor.IntegrationTests;

/// <summary>
/// Dev-only snapshot of how animated inputs and PNG outputs behave, to compare before and after a change to that pipeline.
/// Runs only when MIC_APNG_CORPUS (corpus folder) and MIC_SNAPSHOT_OUT (empty output folder) are set; MIC_FFMPEG is the
/// reference decoder for PNG outputs. Writes outputs plus manifest.jsonl, one row per compression.
/// </summary>
[Collection("Image compression")]
public class ApngWorkflowSnapshot
{
    private static readonly string? CorpusDir = Environment.GetEnvironmentVariable("MIC_APNG_CORPUS");
    private static readonly string? SnapshotDir = Environment.GetEnvironmentVariable("MIC_SNAPSHOT_OUT");
    private static readonly string? Ffmpeg = Environment.GetEnvironmentVariable("MIC_FFMPEG");
    private static readonly string? PngSuiteDir = Environment.GetEnvironmentVariable("MIC_PNGSUITE");

    private record Variant(string Name, OutputFormat Format, uint Quality, bool CopyMetadata, bool Resize = false, bool Watermark = false);

    // Conformance and browser test images: small, about decoding, so a few outputs without metadata copy.
    private static readonly Variant[] DecodeVariants =
    [
        new("keep", OutputFormat.KeepSame, 80, false),
        new("webp80", OutputFormat.Webp, 80, false),
        new("jxl100", OutputFormat.Jxl, 100, false),
        new("gif", OutputFormat.Gif, 80, false),
        new("jpg", OutputFormat.Jpg, 80, false),
    ];

    // Real animations and other animated formats: every output with app defaults (metadata copy on).
    private static readonly Variant[] FullVariants =
    [
        new("keep", OutputFormat.KeepSame, 80, true),
        new("png", OutputFormat.Png, 80, true),
        new("webp80", OutputFormat.Webp, 80, true),
        new("avif80", OutputFormat.avif, 80, true),
        new("jxl80", OutputFormat.Jxl, 80, true),
        new("jxl100", OutputFormat.Jxl, 100, true),
        new("gif", OutputFormat.Gif, 80, true),
        new("jpg", OutputFormat.Jpg, 80, true),
        new("ico", OutputFormat.Ico, 80, true),
        new("png-resize50", OutputFormat.Png, 80, true, Resize: true),
        new("webp-resize50", OutputFormat.Webp, 80, true, Resize: true),
        new("png-watermark", OutputFormat.Png, 80, true, Watermark: true),
        new("webp-watermark", OutputFormat.Webp, 80, true, Watermark: true),
    ];

    private static readonly Variant[] StillVariants = [new("keep", OutputFormat.KeepSame, 80, false)];

    [Fact]
    public async Task Snapshot()
    {
        if (string.IsNullOrEmpty(CorpusDir) || string.IsNullOrEmpty(SnapshotDir) || string.IsNullOrEmpty(Ffmpeg))
            return;

        CreateGeneratedInputs(Path.Combine(CorpusDir, "generated"));
        Directory.CreateDirectory(SnapshotDir);
        string manifestPath = Path.Combine(SnapshotDir, "manifest.jsonl");
        File.Delete(manifestPath);

        var sets = new List<(string Set, string Dir, Variant[] Variants)>
        {
            ("conformance", Path.Combine(CorpusDir, "conformance"), DecodeVariants),
            ("browser-tests", Path.Combine(CorpusDir, "browser-tests"), DecodeVariants),
            ("real", Path.Combine(CorpusDir, "real"), FullVariants),
            ("other-animated", Path.Combine(CorpusDir, "other-animated"), FullVariants),
            ("generated", Path.Combine(CorpusDir, "generated"), FullVariants),
        };
        if (!string.IsNullOrEmpty(PngSuiteDir))
        {
            sets.Add(("pngsuite", PngSuiteDir, StillVariants));
            sets.Add(("pngsuite-bad", Path.Combine(PngSuiteDir, "BAD_IMAGES"), StillVariants));
        }

        using var watermark = new WatermarkOverride(Path.Combine(CorpusDir, "watermark.png"));
        using var manifest = new StreamWriter(manifestPath, append: false, Encoding.UTF8);
        foreach (var (set, dir, variants) in sets)
        {
            foreach (string input in Directory.GetFiles(dir).Where(IsImage).OrderBy(f => f, StringComparer.Ordinal))
            {
                foreach (Variant variant in variants)
                {
                    var row = await RunAsync(set, input, variant);
                    manifest.WriteLine(JsonSerializer.Serialize(row));
                    manifest.Flush();
                }
            }
        }
    }

    private static bool IsImage(string path) =>
        Path.GetExtension(path).ToLowerInvariant() is ".png" or ".webp" or ".avif" or ".jxl" or ".heic" or ".gif" or ".tif" or ".tiff";

    private static async Task<Dictionary<string, object?>> RunAsync(string set, string input, Variant variant)
    {
        string outputDir = Path.Combine(SnapshotDir!, "outputs", set, Path.GetFileName(input), variant.Name);
        if (Directory.Exists(outputDir))
            Directory.Delete(outputDir, recursive: true);

        var settings = new OutputSettings
        {
            Format = variant.Format,
            Quality = variant.Quality,
            CopyMetadata = variant.CopyMetadata,
            ApplyWatermark = variant.Watermark,
            DimensionStrategy = variant.Resize ? DimensionReductionStrategy.Percentage : DimensionReductionStrategy.KeepSame,
            PercentageOfLongEdge = variant.Resize ? 50 : 100,
            OutputLocationSettings = OutputLocationSetting.UserSpecificFolder,
            OutputFolder = outputDir,
        };

        var row = new Dictionary<string, object?>
        {
            ["set"] = set,
            ["input"] = Path.GetFileName(input),
            ["variant"] = variant.Name,
        };

        WarningHelper.Instance.ClearAll();
        var stopwatch = Stopwatch.StartNew();
        string? outputPath = null;
        try
        {
            var media = new MediaFileInfo(Path.GetDirectoryName(input)!, new FileInfo(input));
            row["inputSize"] = $"{media.Width}x{media.Height}";
            outputPath = await new ImageCompressor().ProcessSingleFileAsync(media, multipleSelectPaths: false, settings, forPreview: false);
            row["ok"] = outputPath != null && File.Exists(outputPath);
        }
        catch (Exception ex)
        {
            row["ok"] = false;
            row["error"] = ex.GetType().Name + ": " + FirstLine(ex.Message);
        }
        row["elapsedMs"] = stopwatch.ElapsedMilliseconds;
        row["warnings"] = WarningHelper.Instance.PostCompressionWarnings.Where(w => w.Value.Count > 0).Select(w => w.Key.ToString())
            .Concat(WarningHelper.Instance.CompressionErrors.Where(e => e.Value.Count > 0).Select(e => "error:" + e.Key))
            .OrderBy(w => w).ToList();

        if (outputPath != null && File.Exists(outputPath))
        {
            row["output"] = Path.GetFileName(outputPath);
            row["outputBytes"] = new FileInfo(outputPath).Length;
            row["outputSha"] = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(outputPath)))[..16];
            try { Describe(outputPath, row); }
            catch (Exception ex) { row["describeError"] = ex.GetType().Name + ": " + FirstLine(ex.Message); }
        }
        return row;
    }

    private static string FirstLine(string text) => text.Split('\n')[0].Trim();

    /// <summary>
    /// Records frames, timing and visible pixels. PNG output is decoded by ffmpeg (the fixed reference decoder),
    /// everything else by Magick, so before and after runs are measured the same way.
    /// </summary>
    private static void Describe(string path, Dictionary<string, object?> row)
    {
        bool isPng = Path.GetExtension(path).Equals(".png", StringComparison.OrdinalIgnoreCase);
        if (isPng)
        {
            var chunks = ApngChunkInfo.Read(path);
            row["apngFrames"] = chunks.FrameCount;
            row["apngPlays"] = chunks.Plays;
            row["apngDelays"] = chunks.Delays;
            using (var first = new MagickImage(path, MagickFormat.Png))
                row["firstFrameHash"] = VisibleHash(first);

            var frames = DecodeWithFfmpeg(path);
            row["decoder"] = "ffmpeg";
            row["frames"] = frames.Count;
            row["canvas"] = frames.Count > 0 ? $"{frames[0].Width}x{frames[0].Height}" : null;
            row["frameHashes"] = frames.Select(VisibleHash).ToList();
            foreach (var f in frames) f.Dispose();
            return;
        }

        using var collection = new MagickImageCollection(path);
        row["decoder"] = "magick";
        row["loops"] = collection[0].AnimationIterations;
        row["delaysMs"] = collection.Select(f => f.AnimationTicksPerSecond == 0 ? 0 : f.AnimationDelay * 1000 / (uint)f.AnimationTicksPerSecond).ToList();
        collection.Coalesce();
        row["frames"] = collection.Count;
        row["canvas"] = $"{collection[0].Width}x{collection[0].Height}";
        row["frameHashes"] = collection.Select(f => VisibleHash((MagickImage)f)).ToList();
    }

    // Visible pixels only: colour under fully transparent pixels may differ between encoders.
    private static string VisibleHash(MagickImage frame)
    {
        using var copy = (MagickImage)frame.Clone();
        copy.BackgroundColor = MagickColors.Magenta;
        copy.Alpha(AlphaAction.Remove);
        return Convert.ToHexString(SHA256.HashData(copy.GetPixels().ToByteArray(PixelMapping.RGB)!))[..16];
    }

    private static List<MagickImage> DecodeWithFfmpeg(string path) => FfmpegReference.Decode(Ffmpeg!, path);

    /// <summary>
    /// Inputs that the downloaded corpus lacks: varying delays with a loop count, and a multi-page TIFF.
    /// Written once and reused, so before and after runs see the same bytes.
    /// </summary>
    private static void CreateGeneratedInputs(string dir)
    {
        Directory.CreateDirectory(dir);
        uint[] delays = [10, 50, 100, 25];

        foreach (var (name, format) in new[] { ("varying-delays.webp", MagickFormat.WebP), ("varying-delays.gif", MagickFormat.Gif) })
        {
            string path = Path.Combine(dir, name);
            if (File.Exists(path))
                continue;
            using var collection = new MagickImageCollection();
            for (int i = 0; i < delays.Length; i++)
            {
                var frame = new MagickImage(MagickColors.Transparent, 160, 120);
                new Drawables().FillColor(MagickColors.SteelBlue).Rectangle(10 + i * 30, 30, 50 + i * 30, 90).Draw(frame);
                frame.AnimationTicksPerSecond = 100;
                frame.AnimationDelay = delays[i];
                frame.AnimationIterations = 3;
                frame.Quality = 100;
                collection.Add(frame);
            }
            collection.Write(path, format);
        }

        string tiff = Path.Combine(dir, "three-pages.tiff");
        if (!File.Exists(tiff))
        {
            using var pages = new MagickImageCollection();
            foreach (var color in new[] { MagickColors.Crimson, MagickColors.SeaGreen, MagickColors.Gold })
                pages.Add(new MagickImage(color, 200, 150));
            pages.Write(tiff, MagickFormat.Tiff);
        }
    }

    /// <summary>
    /// Points the app's watermark settings at a test watermark, and puts the user's own settings back afterwards.
    /// </summary>
    private sealed class WatermarkOverride : IDisposable
    {
        private readonly (string Key, bool Had, object? Value)[] _saved;

        public WatermarkOverride(string watermarkPath)
        {
            if (!File.Exists(watermarkPath))
            {
                using var mark = new MagickImage(MagickColors.Transparent, 120, 40);
                new Drawables().FillColor(MagickColors.White).StrokeColor(MagickColors.Black).Rectangle(2, 2, 118, 38).Draw(mark);
                mark.Write(watermarkPath, MagickFormat.Png);
            }

            _saved =
            [
                Save<string>(WatermarkSettingsKeys.WatermarkPath),
                Save<int>(WatermarkSettingsKeys.MinDimension),
            ];
            WatermarkSettings.SetWatermarkPath(watermarkPath);
            WatermarkSettings.SetMinDimension(16);
        }

        private static (string, bool, object?) Save<T>(string key) =>
            AppSettingsManager.TryGet<T>(key, out T value) ? (key, true, value) : (key, false, null);

        public void Dispose()
        {
            foreach (var (key, had, value) in _saved)
            {
                if (!had)
                    AppSettingsManager.Remove(key);
                else if (value is string s)
                    AppSettingsManager.Set(key, s);
                else if (value is int i)
                    AppSettingsManager.Set(key, i);
            }
        }
    }
}

/// <summary>
/// ffmpeg as an independent reference decoder (dev machines only, never shipped): every displayed frame as 8-bit RGBA.
/// </summary>
internal static class FfmpegReference
{
    public static List<MagickImage> Decode(string ffmpeg, string path)
    {
        string framesDir = Path.Combine(Path.GetTempPath(), "mic-ffmpeg-frames", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(framesDir);
        try
        {
            var startInfo = new ProcessStartInfo(ffmpeg)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardError = true,
            };
            foreach (string arg in new[] { "-v", "error", "-nostdin", "-i", path, "-fps_mode", "passthrough", "-pix_fmt", "rgba", Path.Combine(framesDir, "%05d.png") })
                startInfo.ArgumentList.Add(arg);
            using var process = Process.Start(startInfo)!;
            string error = process.StandardError.ReadToEnd();
            process.WaitForExit();
            if (process.ExitCode != 0)
                throw new InvalidOperationException("ffmpeg failed: " + error.Split('\n')[0].Trim());
            return Directory.GetFiles(framesDir, "*.png").OrderBy(f => f, StringComparer.Ordinal)
                .Select(f => new MagickImage(f, MagickFormat.Png)).ToList();
        }
        finally
        {
            Directory.Delete(framesDir, recursive: true);
        }
    }
}

/// <summary>
/// Pillow (Python) as a second independent reference decoder (dev machines only): each frame as shown, 8-bit RGBA.
/// </summary>
internal static class PillowReference
{
    private const string Script = """
        import sys
        from PIL import Image
        image = Image.open(sys.argv[1])
        # default_image: frame 0 is the IDAT image that isn't part of the animation.
        first = 1 if image.info.get("default_image") else 0
        for i in range(first, getattr(image, "n_frames", 1)):
            image.seek(i)
            image.convert("RGBA").save(f"{sys.argv[2]}/{i:05d}.png")
        """;

    public static List<MagickImage> Decode(string python, string path)
    {
        string framesDir = Path.Combine(Path.GetTempPath(), "mic-pillow-frames", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(framesDir);
        string script = Path.Combine(framesDir, "decode.py");
        File.WriteAllText(script, Script);
        try
        {
            var startInfo = new ProcessStartInfo(python) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true };
            foreach (string arg in new[] { "-I", script, path, framesDir })
                startInfo.ArgumentList.Add(arg);
            using var process = Process.Start(startInfo)!;
            string error = process.StandardError.ReadToEnd();
            process.WaitForExit();
            if (process.ExitCode != 0)
                throw new InvalidOperationException("Pillow failed: " + error.Trim().Split('\n')[^1]);
            return Directory.GetFiles(framesDir, "*.png").OrderBy(f => f, StringComparer.Ordinal)
                .Select(f => new MagickImage(f, MagickFormat.Png)).ToList();
        }
        finally
        {
            Directory.Delete(framesDir, recursive: true);
        }
    }
}

/// <summary>
/// Reads the animation chunks of a PNG directly (no decoder involved): frame count, plays and each frame's delay.
/// </summary>
internal sealed record ApngChunkInfo(int FrameCount, int? Plays, List<string> Delays)
{
    public static ApngChunkInfo Read(string path)
    {
        byte[] png = File.ReadAllBytes(path);
        int? plays = null;
        var delays = new List<string>();
        int offset = 8;
        while (offset + 12 <= png.Length)
        {
            int length = (png[offset] << 24) | (png[offset + 1] << 16) | (png[offset + 2] << 8) | png[offset + 3];
            if (length < 0 || offset + 12 + length > png.Length)
                break;
            string type = Encoding.ASCII.GetString(png, offset + 4, 4);
            int data = offset + 8;
            if (type == "acTL" && length >= 8)
                plays = ReadInt(png, data + 4);
            else if (type == "fcTL" && length >= 26)
                delays.Add($"{(png[data + 20] << 8) | png[data + 21]}/{(png[data + 22] << 8) | png[data + 23]}");
            if (type == "IEND")
                break;
            offset += 12 + length;
        }
        return new ApngChunkInfo(delays.Count, plays, delays);
    }

    private static int ReadInt(byte[] b, int i) => (b[i] << 24) | (b[i + 1] << 16) | (b[i + 2] << 8) | b[i + 3];
}
