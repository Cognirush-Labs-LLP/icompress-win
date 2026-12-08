using ImageMagick;
using ImageMagick.Drawing;
using miCompressor.core;
using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;

namespace miCompressor.IntegrationTests;

/// <summary>
/// The app's own APNG decoder and writer. Test files are built here byte by byte, independent of the code under test,
/// and expected pixels follow the APNG specification's dispose and blend rules.
/// </summary>
[Collection("Image compression")]
public class ApngTests : IDisposable
{
    private static readonly byte[] Red = [255, 0, 0, 255];
    private static readonly byte[] Blue = [0, 0, 255, 255];
    private static readonly byte[] Green = [0, 255, 0, 255];
    private static readonly byte[] Clear = [0, 0, 0, 0];
    private const byte DisposeNone = 0, DisposeBackground = 1, DisposePrevious = 2;
    private const byte BlendSource = 0, BlendOver = 1;

    private readonly string _testRoot = Path.Combine(Path.GetTempPath(), "miCompressor-apng-tests", Guid.NewGuid().ToString("N"));

    public ApngTests() => Directory.CreateDirectory(_testRoot);

    [Fact]
    public void DisposeNone_KeepsTheFrameUnderTheNextOne()
    {
        string path = Build(new Apng(4, 4)
            .Frame(4, 4, 0, 0, Red, DisposeNone, BlendOver)
            .Frame(2, 2, 0, 0, Blue, DisposeNone, BlendOver));

        using var frames = ApngDecoder.Read(path);

        Assert.Equal(2, frames.Count);
        AssertQuadrants(frames[1], topLeft: Blue, topRight: Red, bottomLeft: Red, bottomRight: Red);
    }

    [Fact]
    public void DisposeBackground_ClearsTheFramesArea()
    {
        string path = Build(new Apng(4, 4)
            .Frame(4, 4, 0, 0, Red, DisposeBackground, BlendOver)
            .Frame(2, 2, 2, 2, Blue, DisposeNone, BlendOver));

        using var frames = ApngDecoder.Read(path);

        AssertQuadrants(frames[0], Red, Red, Red, Red);
        AssertQuadrants(frames[1], topLeft: Clear, topRight: Clear, bottomLeft: Clear, bottomRight: Blue);
    }

    [Fact]
    public void DisposePrevious_RestoresTheCanvasFromBeforeTheFrame()
    {
        string path = Build(new Apng(4, 4)
            .Frame(4, 4, 0, 0, Red, DisposeNone, BlendOver)
            .Frame(2, 2, 0, 0, Blue, DisposePrevious, BlendOver)
            .Frame(2, 2, 2, 2, Green, DisposeNone, BlendOver));

        using var frames = ApngDecoder.Read(path);

        AssertQuadrants(frames[1], topLeft: Blue, topRight: Red, bottomLeft: Red, bottomRight: Red);
        AssertQuadrants(frames[2], topLeft: Red, topRight: Red, bottomLeft: Red, bottomRight: Green);
    }

    [Fact]
    public void DisposePrevious_OnTheFirstFrame_ActsAsBackground()
    {
        string path = Build(new Apng(4, 4)
            .Frame(4, 4, 0, 0, Red, DisposePrevious, BlendOver)
            .Frame(2, 2, 2, 2, Blue, DisposeNone, BlendOver));

        using var frames = ApngDecoder.Read(path);

        AssertQuadrants(frames[1], topLeft: Clear, topRight: Clear, bottomLeft: Clear, bottomRight: Blue);
    }

    [Theory]
    [InlineData(BlendSource)]
    [InlineData(BlendOver)]
    public void TransparentFrame_ReplacesWithSource_AndChangesNothingWithOver(byte blend)
    {
        string path = Build(new Apng(4, 4)
            .Frame(4, 4, 0, 0, Red, DisposeNone, BlendOver)
            .Frame(2, 2, 0, 0, Clear, DisposeNone, blend));

        using var frames = ApngDecoder.Read(path);

        AssertQuadrants(frames[1], topLeft: blend == BlendSource ? Clear : Red, topRight: Red, bottomLeft: Red, bottomRight: Red);
    }

    [Fact]
    public void SemiTransparentFrame_IsBlendedOverThePreviousOne()
    {
        string path = Build(new Apng(4, 4)
            .Frame(4, 4, 0, 0, Red, DisposeNone, BlendOver)
            .Frame(4, 4, 0, 0, [0, 0, 255, 128], DisposeNone, BlendOver));

        using var frames = ApngDecoder.Read(path);

        byte[] pixel = Pixel(frames[1], 1, 1);
        Assert.InRange(pixel[0], 125, 129);
        Assert.Equal(0, pixel[1]);
        Assert.InRange(pixel[2], 126, 130);
        Assert.Equal(255, pixel[3]);
    }

    [Fact]
    public void DefaultImageWithoutFcTL_IsNotPartOfTheAnimation()
    {
        string path = Build(new Apng(4, 4) { HiddenDefaultImage = Red }
            .Frame(4, 4, 0, 0, Green, DisposeNone, BlendOver));

        using var frames = ApngDecoder.Read(path);

        Assert.Single(frames);
        AssertQuadrants(frames[0], Green, Green, Green, Green);
    }

    [Fact]
    public void DelaysAndPlayCount_AreKept()
    {
        string path = Build(new Apng(4, 4) { Plays = 3 }
            .Frame(4, 4, 0, 0, Red, DisposeNone, BlendOver, delayNum: 7, delayDen: 0)
            .Frame(4, 4, 0, 0, Blue, DisposeNone, BlendOver, delayNum: 1, delayDen: 3));

        using var frames = ApngDecoder.Read(path);

        Assert.All(frames, f => Assert.Equal(3u, f.AnimationIterations));
        // Milliseconds for every frame; a denominator of 0 means 100.
        Assert.Equal((70u, 1000), (frames[0].AnimationDelay, frames[0].AnimationTicksPerSecond));
        Assert.Equal((333u, 1000), (frames[1].AnimationDelay, frames[1].AnimationTicksPerSecond));
    }

    [Fact]
    public void PaletteFrames_UseThePaletteAndItsTransparency()
    {
        // Palette: 0 = red (opaque), 1 = blue (fully transparent by tRNS).
        var apng = new Apng(4, 4) { Palette = [255, 0, 0, 0, 0, 255], PaletteAlpha = [255, 0] }
            .Frame(4, 4, 0, 0, [0], DisposeNone, BlendOver)
            .Frame(2, 2, 0, 0, [1], DisposeNone, BlendSource);
        string path = Build(apng);

        using var frames = ApngDecoder.Read(path);

        AssertQuadrants(frames[0], Red, Red, Red, Red);
        Assert.Equal(0, Pixel(frames[1], 0, 0)[3]);
        Assert.Equal(Red, Pixel(frames[1], 3, 3));
    }

    [Fact]
    public void PngWithoutAnimationChunks_ReadsAsOneImage()
    {
        string path = Path.Combine(_testRoot, "still.png");
        using (var still = new MagickImage(MagickColors.Red, 4, 4))
            still.Write(path, MagickFormat.Png);

        using var frames = ApngDecoder.Read(path);

        Assert.Single(frames);
    }

    public static TheoryData<string> BrokenAnimations => new()
    {
        "frame count too high",
        "frame count zero",
        "sequence gap",
        "fdAT without fcTL",
        "frame outside canvas",
        "frame without data",
    };

    [Theory]
    [MemberData(nameof(BrokenAnimations))]
    public void BrokenAnimation_IsRejected(string broken)
    {
        string path = Build(CreateBroken(broken));

        Assert.Throws<InvalidDataException>(() => ApngDecoder.Read(path));
    }

    [Theory]
    [InlineData(OutputFormat.Png)]
    [InlineData(OutputFormat.Webp)]
    [InlineData(OutputFormat.Jpg)]
    public async Task BrokenAnimation_FailsToCompress_WithoutOutput(OutputFormat format)
    {
        string path = Build(CreateBroken("frame count too high"));
        string outputFolder = Path.Combine(_testRoot, "output-broken");

        await Assert.ThrowsAsync<InvalidDataException>(() => CompressAsync(path, format, outputFolder: outputFolder));

        Assert.False(Directory.Exists(outputFolder) && Directory.EnumerateFiles(outputFolder).Any());
    }

    private static Apng CreateBroken(string broken)
    {
        var apng = new Apng(4, 4)
            .Frame(4, 4, 0, 0, Red, DisposeNone, BlendOver)
            .Frame(2, 2, 0, 0, Blue, DisposeNone, BlendOver);
        switch (broken)
        {
            case "frame count too high": apng.FrameCountOverride = 3; break;
            case "frame count zero": apng.FrameCountOverride = 0; break;
            case "sequence gap": apng.SequenceGap = true; break;
            case "fdAT without fcTL": apng.DropSecondFcTL = true; break;
            case "frame outside canvas": apng.Frame(2, 2, 3, 3, Blue, DisposeNone, BlendOver); break;
            case "frame without data": apng.EmptySecondFrame = true; break;
        }
        return apng;
    }

    [Fact]
    public void Writer_RoundTrip_KeepsFramesDelaysPlaysAndTransparency()
    {
        uint[] delays = [10, 50, 1, 25];
        int[] ticks = [100, 100, 3, 1000];
        using var source = new MagickImageCollection();
        for (int i = 0; i < delays.Length; i++)
        {
            var frame = new MagickImage(MagickColors.Transparent, 40, 30);
            new Drawables().FillColor(new MagickColor(200, 40, 40, 160)).Rectangle(i * 8, 5, i * 8 + 12, 20).Draw(frame);
            frame.AnimationDelay = delays[i];
            frame.AnimationTicksPerSecond = ticks[i];
            frame.AnimationIterations = 2;
            frame.GifDisposeMethod = GifDisposeMethod.Background; // each frame is the whole picture, as decoders mark them
            source.Add(frame);
        }
        string path = Path.Combine(_testRoot, "round-trip.png");
        using (var copy = (MagickImageCollection)source.Clone())
            ApngWriter.Write(copy, path);

        using var read = ApngDecoder.Read(path);

        Assert.Equal(source.Count, read.Count);
        for (int i = 0; i < source.Count; i++)
        {
            Assert.Equal((uint)Math.Round(delays[i] * 1000.0 / ticks[i]), read[i].AnimationDelay);
            Assert.Equal(1000, read[i].AnimationTicksPerSecond);
            Assert.Equal(2u, read[i].AnimationIterations);
            Assert.Equal(source[i].GetPixels().ToByteArray(PixelMapping.RGBA), read[i].GetPixels().ToByteArray(PixelMapping.RGBA));
        }
        using var firstFrame = new MagickImage(path, MagickFormat.Png); // viewers without APNG support show frame 0
        Assert.Equal(source[0].GetPixels().ToByteArray(PixelMapping.RGBA), firstFrame.GetPixels().ToByteArray(PixelMapping.RGBA));
    }

    [Fact]
    public void Writer_StoresPartialFramesAsTheWholePicture()
    {
        using var source = new MagickImageCollection();
        for (int i = 0; i < 3; i++)
        {
            var frame = new MagickImage(MagickColors.SkyBlue, 60, 40);
            new Drawables().FillColor(MagickColors.OrangeRed).Rectangle(5 + i * 15, 10, 15 + i * 15, 30).Draw(frame);
            frame.AnimationDelay = 10;
            source.Add(frame);
        }
        using var expected = (MagickImageCollection)source.Clone();
        source.Optimize(); // frames 2 and 3 become small patches with offsets
        Assert.True(source[1].Width < 60);
        string path = Path.Combine(_testRoot, "partial.png");

        ApngWriter.Write(source, path);

        using var read = ApngDecoder.Read(path);
        Assert.Equal(3, read.Count);
        for (int i = 0; i < 3; i++)
            Assert.Equal(expected[i].GetPixels().ToByteArray(PixelMapping.RGB), read[i].GetPixels().ToByteArray(PixelMapping.RGB));
    }

    [Theory]
    [InlineData(OutputFormat.Png)]
    [InlineData(OutputFormat.Webp)]
    [InlineData(OutputFormat.Jxl)]
    public async Task SemiTransparentPixels_ThatDontChange_KeepTheirAlpha(OutputFormat format)
    {
        // Resizing coalesces the frames; coalescing them again would blend these pixels twice.
        // (Resized, so the output can't fall back to the original file.)
        string path = Build(new Apng(16, 8)
            .Frame(16, 8, 0, 0, [0, 0, 255, 128], DisposeNone, BlendSource)
            .Frame(4, 4, 0, 0, Red, DisposeNone, BlendOver));

        string output = await CompressAsync(path, format, quality: 100, resizePercent: 50);

        using var frames = TestFileHelper.ReadFrames(output);
        frames[0].Alpha(AlphaAction.Set);
        frames.Coalesce();
        Assert.Equal(2, frames.Count);
        Assert.Equal((8u, 4u), (frames[1].Width, frames[1].Height));
        Assert.Equal(Red, Pixel(frames[1], 0, 0));
        Assert.InRange(Pixel(frames[1], 6, 2)[3], 126, 130);
    }

    [Theory]
    [InlineData(10u, 100, 10, 100)]
    [InlineData(5u, 0, 5, 100)]
    [InlineData(100_000u, 1000, 50_000, 500)]
    public void Writer_DelayFitsSixteenBits(uint delay, int ticks, int expectedNum, int expectedDen)
    {
        Assert.Equal(((ushort)expectedNum, (ushort)expectedDen), ApngWriter.Delay(delay, ticks));
    }

    [Theory]
    [InlineData(OutputFormat.KeepSame)]
    [InlineData(OutputFormat.Webp)]
    [InlineData(OutputFormat.Jxl)]
    [InlineData(OutputFormat.Gif)]
    public async Task AnimatedPng_ToAnimatedFormats_ShowsTheSameFrames(OutputFormat format)
    {
        // Uses every dispose and blend rule, so a decoder that ignores them shows different frames.
        // Each delay has its own denominator: JPEG XL has one tick rate for the whole animation.
        string path = Build(new Apng(8, 8) { Plays = 2 }
            .Frame(8, 8, 0, 0, Red, DisposeNone, BlendOver, delayNum: 1, delayDen: 5)
            .Frame(4, 4, 0, 0, Blue, DisposePrevious, BlendOver, delayNum: 30, delayDen: 100)
            .Frame(4, 4, 4, 4, Clear, DisposeBackground, BlendSource, delayNum: 400, delayDen: 1000)
            .Frame(4, 4, 4, 0, Green, DisposeNone, BlendOver, delayNum: 1, delayDen: 2));
        using var expected = ApngDecoder.Read(path);

        string output = await CompressAsync(path, format, quality: 100);

        using var actual = TestFileHelper.ReadFrames(output);
        actual[0].Alpha(AlphaAction.Set); // else Coalesce turns later transparent areas black, which viewers don't
        actual.Coalesce();
        Assert.Equal(expected.Count, actual.Count);
        for (int i = 0; i < expected.Count; i++)
        {
            Assert.Equal(200 + i * 100, (int)(actual[i].AnimationDelay * 1000 / actual[i].AnimationTicksPerSecond));
            Assert.Equal(VisiblePixels(expected[i]), VisiblePixels(actual[i]));
        }
        Assert.Equal(2u, actual[0].AnimationIterations);
    }

    [Fact]
    public void Writer_KeepsTransparency_WhenTheFirstFrameHasNoAlphaChannel()
    {
        // Magick's WebP reader gives this opaque first frame no alpha channel, and the area cleared later as a transparent patch.
        using (var decoded = ApngDecoder.Read(Build(new Apng(8, 8)
            .Frame(8, 8, 0, 0, Red, DisposeNone, BlendOver)
            .Frame(4, 4, 4, 4, Clear, DisposeNone, BlendSource))))
            decoded.Write(Path.Combine(_testRoot, "source.webp"), new ImageMagick.Formats.WebPWriteDefines { Lossless = true });
        using var frames = new MagickImageCollection(Path.Combine(_testRoot, "source.webp"));
        Assert.False(frames[0].HasAlpha);
        string path = Path.Combine(_testRoot, "from-webp.png");

        ApngWriter.Write(frames, path);

        using var written = ApngDecoder.Read(path);
        AssertQuadrants(written[1], topLeft: Red, topRight: Red, bottomLeft: Red, bottomRight: Clear); // transparent, not black
    }

    [Theory]
    [InlineData(MagickFormat.WebP, ".webp")]
    [InlineData(MagickFormat.Gif, ".gif")]
    [InlineData(MagickFormat.Tiff, ".tiff")]
    public async Task OtherAnimatedFormats_ToPng_BecomeAnAnimatedPng(MagickFormat inputFormat, string extension)
    {
        string path = Path.Combine(_testRoot, "animated" + extension);
        using (var source = new MagickImageCollection())
        {
            foreach (var color in new[] { MagickColors.Red, MagickColors.Blue, MagickColors.Green })
            {
                var frame = new MagickImage(color, 32, 32) { AnimationDelay = 20, Quality = 100 };
                source.Add(frame);
            }
            source.Write(path, inputFormat);
        }

        string output = await CompressAsync(path, OutputFormat.Png);

        using var frames = ApngDecoder.Read(output);
        Assert.Equal(3, frames.Count);
        byte[] middle = Pixel(frames[1], 16, 16); // lossy WebP may move a solid colour slightly
        Assert.True(middle[0] < 10 && middle[1] < 10 && middle[2] > 245, string.Join(",", middle));
    }

    private async Task<string> CompressAsync(string inputPath, OutputFormat format, uint quality = 80, string? outputFolder = null, int resizePercent = 100)
    {
        var settings = new OutputSettings
        {
            Format = format,
            Quality = quality,
            CopyMetadata = false,
            RetainDateTime = false,
            DimensionStrategy = resizePercent == 100 ? DimensionReductionStrategy.KeepSame : DimensionReductionStrategy.Percentage,
            PercentageOfLongEdge = resizePercent,
            OutputLocationSettings = OutputLocationSetting.UserSpecificFolder,
            OutputFolder = outputFolder ?? Path.Combine(_testRoot, "output-" + Guid.NewGuid().ToString("N")),
        };
        var media = new MediaFileInfo(Path.GetDirectoryName(inputPath)!, new FileInfo(inputPath));
        string output = await new ImageCompressor().ProcessSingleFileAsync(media, multipleSelectPaths: false, settings, forPreview: false);
        Assert.True(File.Exists(output));
        return output;
    }

    private string Build(Apng apng)
    {
        string path = Path.Combine(_testRoot, Guid.NewGuid().ToString("N") + ".png");
        File.WriteAllBytes(path, apng.ToBytes());
        return path;
    }

    private static byte[] Pixel(IMagickImage<byte> image, int x, int y)
    {
        using var pixels = image.GetPixels();
        return pixels.GetValue(x, y)!.Length == 4 ? pixels.GetValue(x, y)! : [.. pixels.GetValue(x, y)!, 255];
    }

    // 4×4 canvas checks one pixel per 2×2 quadrant; larger canvases scale the same way.
    private static void AssertQuadrants(IMagickImage<byte> image, byte[] topLeft, byte[] topRight, byte[] bottomLeft, byte[] bottomRight)
    {
        int half = (int)image.Width / 2;
        AssertPixel(image, 0, 0, topLeft);
        AssertPixel(image, half, 0, topRight);
        AssertPixel(image, 0, half, bottomLeft);
        AssertPixel(image, half, half, bottomRight);
    }

    private static void AssertPixel(IMagickImage<byte> image, int x, int y, byte[] expected)
    {
        byte[] actual = Pixel(image, x, y);
        if (expected[3] == 0)
            Assert.True(actual[3] == 0, $"pixel {x},{y}: expected transparent, got {string.Join(",", actual)}");
        else
            Assert.True(expected.SequenceEqual(actual), $"pixel {x},{y}: expected {string.Join(",", expected)}, got {string.Join(",", actual)}");
    }

    // What a viewer shows: colour under fully transparent pixels doesn't matter.
    private static byte[] VisiblePixels(IMagickImage<byte> frame)
    {
        using var copy = frame.Clone();
        copy.BackgroundColor = MagickColors.Magenta;
        copy.Alpha(AlphaAction.Remove);
        return copy.GetPixels().ToByteArray(PixelMapping.RGB)!;
    }

    public void Dispose()
    {
        if (Directory.Exists(_testRoot))
            Directory.Delete(_testRoot, recursive: true);
    }

    /// <summary>
    /// Builds APNG files chunk by chunk, with solid-colour frames: RGBA 8-bit, or palette when <see cref="Palette"/> is set.
    /// </summary>
    private sealed class Apng(uint width, uint height)
    {
        private readonly List<(uint W, uint H, uint X, uint Y, byte[] Pixel, byte Dispose, byte Blend, ushort Num, ushort Den)> _frames = [];
        public uint Plays { get; init; }
        public byte[]? HiddenDefaultImage { get; init; }
        public byte[]? Palette { get; init; }
        public byte[]? PaletteAlpha { get; init; }
        public uint? FrameCountOverride { get; set; }
        public bool SequenceGap { get; set; }
        public bool DropSecondFcTL { get; set; }
        public bool EmptySecondFrame { get; set; }

        public Apng Frame(uint w, uint h, uint x, uint y, byte[] pixel, byte dispose, byte blend, ushort delayNum = 10, ushort delayDen = 100)
        {
            _frames.Add((w, h, x, y, pixel, dispose, blend, delayNum, delayDen));
            return this;
        }

        public byte[] ToBytes()
        {
            using var png = new MemoryStream();
            png.Write([137, 80, 78, 71, 13, 10, 26, 10]);
            var ihdr = new byte[13];
            BinaryPrimitives.WriteUInt32BigEndian(ihdr, width);
            BinaryPrimitives.WriteUInt32BigEndian(ihdr.AsSpan(4), height);
            ihdr[8] = 8;
            ihdr[9] = (byte)(Palette != null ? 3 : 6);
            Chunk(png, "IHDR", ihdr);
            if (Palette != null)
                Chunk(png, "PLTE", Palette);
            if (PaletteAlpha != null)
                Chunk(png, "tRNS", PaletteAlpha);

            var actl = new byte[8];
            BinaryPrimitives.WriteUInt32BigEndian(actl, FrameCountOverride ?? (uint)_frames.Count);
            BinaryPrimitives.WriteUInt32BigEndian(actl.AsSpan(4), Plays);
            Chunk(png, "acTL", actl);

            if (HiddenDefaultImage != null)
                Chunk(png, "IDAT", Compress(width, height, HiddenDefaultImage));

            uint sequence = 0;
            for (int i = 0; i < _frames.Count; i++)
            {
                var f = _frames[i];
                if (!(DropSecondFcTL && i == 1))
                {
                    var fctl = new byte[26];
                    BinaryPrimitives.WriteUInt32BigEndian(fctl, sequence++);
                    BinaryPrimitives.WriteUInt32BigEndian(fctl.AsSpan(4), f.W);
                    BinaryPrimitives.WriteUInt32BigEndian(fctl.AsSpan(8), f.H);
                    BinaryPrimitives.WriteUInt32BigEndian(fctl.AsSpan(12), f.X);
                    BinaryPrimitives.WriteUInt32BigEndian(fctl.AsSpan(16), f.Y);
                    BinaryPrimitives.WriteUInt16BigEndian(fctl.AsSpan(20), f.Num);
                    BinaryPrimitives.WriteUInt16BigEndian(fctl.AsSpan(22), f.Den);
                    fctl[24] = f.Dispose;
                    fctl[25] = f.Blend;
                    Chunk(png, "fcTL", fctl);
                }
                if (EmptySecondFrame && i == 1)
                    continue;

                byte[] data = Compress(f.W, f.H, f.Pixel);
                if (i == 0 && HiddenDefaultImage == null)
                {
                    Chunk(png, "IDAT", data);
                    continue;
                }
                if (SequenceGap && i == 1)
                    sequence++;
                var fdat = new byte[data.Length + 4];
                BinaryPrimitives.WriteUInt32BigEndian(fdat, sequence++);
                data.CopyTo(fdat, 4);
                Chunk(png, "fdAT", fdat);
            }
            Chunk(png, "IEND", []);
            return png.ToArray();
        }

        // Scanlines of filter type 0 (none), each pixel the given bytes.
        private static byte[] Compress(uint w, uint h, byte[] pixel)
        {
            using var raw = new MemoryStream();
            for (int y = 0; y < h; y++)
            {
                raw.WriteByte(0);
                for (int x = 0; x < w; x++)
                    raw.Write(pixel);
            }
            using var compressed = new MemoryStream();
            using (var zlib = new ZLibStream(compressed, CompressionLevel.Optimal, leaveOpen: true))
                zlib.Write(raw.ToArray());
            return compressed.ToArray();
        }

        private static void Chunk(Stream png, string type, byte[] data)
        {
            byte[] typeBytes = Encoding.ASCII.GetBytes(type);
            var header = new byte[4];
            BinaryPrimitives.WriteUInt32BigEndian(header, (uint)data.Length);
            png.Write(header);
            png.Write(typeBytes);
            png.Write(data);
            var crc = new byte[4];
            BinaryPrimitives.WriteUInt32BigEndian(crc, Crc32([.. typeBytes, .. data]));
            png.Write(crc);
        }

        private static uint Crc32(byte[] bytes)
        {
            uint crc = 0xFFFFFFFF;
            foreach (byte b in bytes)
            {
                crc ^= b;
                for (int k = 0; k < 8; k++)
                    crc = (crc & 1) != 0 ? 0xEDB88320 ^ (crc >> 1) : crc >> 1;
            }
            return ~crc;
        }
    }
}
