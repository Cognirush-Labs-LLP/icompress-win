using ImageMagick;
using ImageMagick.Drawing;
using miCompressor.core;

namespace miCompressor.IntegrationTests;

/// <summary>
/// File and folder names in any language must not change the result. Some of the bundled tools only understand names in the PC's own code page:
/// anything else reaches them as "????", and they fail or are silently skipped. So each output is compared with the same image under a plain English name.
/// </summary>
[Collection("Image compression")]
public class FileNameTests : IDisposable
{
    private const int Width = 160, Height = 120, FrameCount = 4;
    private static readonly DateTime Created = new(2019, 3, 4, 5, 6, 7), Modified = new(2020, 8, 9, 10, 11, 12);
    private readonly string _root = Directory.CreateTempSubdirectory("mic-names-").FullName;

    public void Dispose()
    {
        foreach (string file in Directory.EnumerateFiles(_root, "*", SearchOption.AllDirectories))
            File.SetAttributes(file, FileAttributes.Normal);
        Directory.Delete(_root, recursive: true);
    }

    /// <summary>In the Japanese code page the second byte of 表 and ソ is a backslash, which breaks tools even on a Japanese PC.</summary>
    public static readonly string[] Names = ["Фото", "表ソ 照片", "Größe İı 🖼 q'1 %20 #&"];

    [Theory]
    [InlineData("animated.gif", OutputFormat.Gif, false)]
    [InlineData("animated.gif", OutputFormat.Gif, true)]
    [InlineData("animated.gif", OutputFormat.Png, false)]
    [InlineData("animated.gif", OutputFormat.Png, true)]
    [InlineData("animated.png", OutputFormat.Png, false)]
    [InlineData("still.png", OutputFormat.Gif, false)]
    [InlineData("still.png", OutputFormat.Png, false)]
    [InlineData("still.png", OutputFormat.Ico, false)]
    [InlineData("photo.jpg", OutputFormat.Jpg, true)]
    [InlineData("photo.jpg", OutputFormat.Webp, true)]
    [InlineData("photo.jpg", OutputFormat.avif, true)]
    [InlineData("photo.jpg", OutputFormat.Jxl, true)]
    public async Task Output_IsTheSameForEveryName(string source, OutputFormat format, bool resize)
    {
        OutputSettings settings = Settings(format);
        if (resize)
        {
            settings.DimensionStrategy = DimensionReductionStrategy.Percentage;
            settings.PercentageOfLongEdge = 50;
        }

        string expected = await CompressAsync("plain", source, settings);
        if (format != OutputFormat.Ico)
        {
            using var frames = TestFileHelper.ReadFrames(expected);
            Assert.Equal(source.StartsWith("animated") ? FrameCount : 1, frames.Count);
        }

        foreach (string name in Names)
        {
            string actual = await CompressAsync(name, source, settings);
            Assert.True(File.ReadAllBytes(expected).AsSpan().SequenceEqual(File.ReadAllBytes(actual)), $"Different output for {name}");
        }
    }

    /// <summary>
    /// The temp folder is under the Windows user's name, and doesn't hold the app's own folders yet the first time the app runs.
    /// </summary>
    [Theory]
    [InlineData("first run", "animated.gif", OutputFormat.Png)]
    [InlineData("Юрий 猫", "animated.gif", OutputFormat.Gif)]
    [InlineData("Юрий 猫", "animated.gif", OutputFormat.Png)]
    [InlineData("Юрий 猫", "animated.png", OutputFormat.Png)]
    [InlineData("Юрий 猫", "still.png", OutputFormat.Ico)]
    public async Task TempFolder_CanHaveAnyName_AndBeEmpty(string userName, string source, OutputFormat format)
    {
        OutputSettings settings = Settings(format);
        settings.DimensionStrategy = DimensionReductionStrategy.Percentage;
        settings.PercentageOfLongEdge = 50;
        string expected = await CompressAsync("plain", source, settings);

        string? temp = Environment.GetEnvironmentVariable("TMP");
        Environment.SetEnvironmentVariable("TMP", Directory.CreateDirectory(Path.Combine(_root, userName)).FullName);
        try
        {
            foreach (string name in new[] { "plain2", "Фото" })
                Assert.Equal(File.ReadAllBytes(expected), File.ReadAllBytes(await CompressAsync(name, source, settings)));
        }
        finally
        {
            Environment.SetEnvironmentVariable("TMP", temp);
        }
    }

    [Theory]
    [InlineData("plain")]
    [InlineData("Фото")]
    public async Task ReadOnlyFile_IsCompressed(string name)
    {
        OutputSettings settings = Settings(OutputFormat.Png);
        settings.RetainDateTime = true;
        string path = CreateSource(name, "animated.gif");
        File.SetAttributes(path, FileAttributes.ReadOnly);
        try
        {
            string output = await CompressFileAsync(path, settings);

            Assert.Equal(Modified, File.GetLastWriteTime(output));
            Assert.Equal([output], Directory.GetFiles(Path.GetDirectoryName(output)!)); // the tools leave nothing behind
        }
        finally
        {
            File.SetAttributes(path, FileAttributes.Normal);
        }
    }

    [Theory]
    [InlineData("plain", true, false)]
    [InlineData("plain", true, true)]
    [InlineData("plain", false, false)]
    [InlineData("Фото", true, false)]
    [InlineData("Фото", true, true)]
    [InlineData("Фото", false, false)]
    [InlineData("表ソ 照片", true, true)]
    [InlineData("Größe İı 🖼 q'1 %20 #&", true, true)]
    public async Task Metadata_FollowsTheSettings(string name, bool copyMetadata, bool skipSensitive)
    {
        OutputSettings settings = Settings(OutputFormat.KeepSame);
        settings.CopyMetadata = copyMetadata;
        settings.SkipSensitiveMetadata = skipSensitive;

        string output = await CompressAsync(name, "photo.jpg", settings);

        using var image = new MagickImage(output);
        IExifProfile? exif = image.GetExifProfile();
        Assert.Equal(copyMetadata ? "Region test" : null, exif?.GetValue(ExifTag.Artist)?.Value);
        Assert.Equal(copyMetadata && !skipSensitive, exif?.GetValue(ExifTag.GPSLatitude) != null);
    }

    [Fact]
    public async Task MetadataInOtherLanguages_IsKept()
    {
        const string text = "Größe Фото 猫";
        OutputSettings settings = Settings(OutputFormat.KeepSame);
        settings.CopyIPTC = true;
        settings.CopyXMP = true;
        string path = CreateSource("Фото", "photo.jpg");
        string[] arguments = [$"-EXIF:Artist={text}", $"-XMP:Title={text}", "-IPTC:CodedCharacterSet=UTF8", $"-IPTC:Caption-Abstract={text}", "-overwrite_original", path];
        var exifTool = new ProcessExecutor(@"exiftool\exiftool_files\perl.exe");
        Assert.Equal(0, exifTool.Execute("exiftool.pl -charset filename=utf8 -@ -", workingDirectory: Path.GetDirectoryName(exifTool.ExePath), input: string.Join("\n", arguments)));

        using var image = new MagickImage(await CompressFileAsync(path, settings));

        Assert.Equal(text, image.GetExifProfile()?.GetValue(ExifTag.Artist)?.Value);
        Assert.Equal(text, image.GetIptcProfile()?.GetValue(IptcTag.Caption)?.Value);
        Assert.Contains(text, System.Text.Encoding.UTF8.GetString(image.GetXmpProfile()!.ToByteArray()!));
    }

    [Theory]
    [InlineData("plain", "photo.jpg", OutputFormat.Webp)]
    [InlineData("plain", "animated.gif", OutputFormat.Gif)]
    [InlineData("Фото", "photo.jpg", OutputFormat.Webp)]
    [InlineData("表ソ 照片", "animated.gif", OutputFormat.Gif)]
    [InlineData("Größe İı 🖼 q'1 %20 #&", "photo.jpg", OutputFormat.Jxl)]
    public async Task CreatedAndModifiedTime_AreKept(string name, string source, OutputFormat format)
    {
        OutputSettings settings = Settings(format);
        settings.RetainDateTime = true;

        string output = await CompressAsync(name, source, settings);

        Assert.Equal(Created, File.GetCreationTime(output));
        Assert.Equal(Modified, File.GetLastWriteTime(output));
    }

    [Theory]
    [InlineData("plain")]
    [InlineData("Фото")]
    [InlineData("表ソ 照片")]
    public async Task ReplaceOriginal_ReplacesTheFile(string name)
    {
        OutputSettings settings = Settings(OutputFormat.KeepSame);
        settings.OutputLocationSettings = OutputLocationSetting.ReplaceOriginal;
        settings.DimensionStrategy = DimensionReductionStrategy.Percentage;
        settings.PercentageOfLongEdge = 50;
        string source = CreateSource(name, "animated.gif");

        await CompressFileAsync(source, settings);

        using var frames = new MagickImageCollection(source);
        Assert.Equal(FrameCount, frames.Count);
        Assert.Equal((uint)Width / 2, frames[0].Page.Width);
    }

    /// <summary>The app can't write TIFF, so Keep Same saves it as JPEG: beside the original as .jpg, never as JPEG data in the .tif.</summary>
    [Fact]
    public async Task ReplaceOriginal_FormatItCantWrite_SavesJpegBeside_AndKeepsTheOriginal()
    {
        OutputSettings settings = Settings(OutputFormat.KeepSame);
        settings.OutputLocationSettings = OutputLocationSetting.ReplaceOriginal;
        string source = CreateSource("scan", "still.tif");
        byte[] original = File.ReadAllBytes(source);

        await CompressFileAsync(source, settings);

        Assert.Equal(original, File.ReadAllBytes(source));
        using var jpeg = new MagickImage(Path.ChangeExtension(source, ".jpg"));
        Assert.Equal(MagickFormat.Jpeg, jpeg.Format);
    }

    [Fact]
    public async Task ReplaceOriginal_FormatItCantWrite_NeverOverwritesAnExistingJpeg()
    {
        OutputSettings settings = Settings(OutputFormat.KeepSame);
        settings.OutputLocationSettings = OutputLocationSetting.ReplaceOriginal;
        string source = CreateSource("scan", "still.tif");
        byte[] original = File.ReadAllBytes(source);
        string existing = Path.ChangeExtension(source, ".jpg");
        File.WriteAllBytes(existing, [1, 2, 3]);
        var media = new MediaFileInfo(Path.GetDirectoryName(source)!, new FileInfo(source));
        await TestFileHelper.WaitUntil(() => media.Width == Width && media.Height == Height, TimeSpan.FromSeconds(5));

        await Assert.ThrowsAsync<ReplaceTargetExistsException>(() =>
            new ImageCompressor().ProcessSingleFileAsync(media, multipleSelectPaths: false, settings, forPreview: false));

        Assert.Equal(original, File.ReadAllBytes(source));
        Assert.Equal([1, 2, 3], File.ReadAllBytes(existing));
    }

    private OutputSettings Settings(OutputFormat format) => new()
    {
        Format = format,
        Quality = 70,
        AllowLossyPNG = true,
        CopyMetadata = true,
        RetainDateTime = false,
        DimensionStrategy = DimensionReductionStrategy.KeepSame,
        OutputLocationSettings = OutputLocationSetting.InCompressedFolder,
    };

    private async Task<string> CompressAsync(string name, string source, OutputSettings settings)
    {
        string output = await CompressFileAsync(CreateSource(name, source), settings);
        Assert.True(File.Exists(output), $"No output for {name}");
        return output;
    }

    private static async Task<string> CompressFileAsync(string path, OutputSettings settings)
    {
        var media = new MediaFileInfo(Path.GetDirectoryName(path)!, new FileInfo(path));
        await TestFileHelper.WaitUntil(() => media.Width == Width && media.Height == Height, TimeSpan.FromSeconds(5));
        bool? success = null;
        var compressor = new ImageCompressor();
        compressor.ImageCompressed += (_, args) => success = args.Success;
        string output = await compressor.ProcessSingleFileAsync(media, multipleSelectPaths: false, settings, forPreview: false);
        Assert.True(success, $"Compression failed for {path}");
        return output;
    }

    /// <summary>
    /// Creates the source image with the name used for both the file and its folder.
    /// </summary>
    private string CreateSource(string name, string source)
    {
        string path = Path.Combine(Directory.CreateDirectory(Path.Combine(_root, name)).FullName, name + Path.GetExtension(source));
        if (source.StartsWith("animated"))
        {
            using var frames = new MagickImageCollection();
            for (int i = 0; i < FrameCount; i++)
            {
                MagickImage frame = Frame(i);
                frame.AnimationTicksPerSecond = 100;
                frame.AnimationDelay = 20;
                frames.Add(frame);
            }
            if (source.EndsWith(".gif"))
                File.WriteAllBytes(path, frames.ToByteArray(MagickFormat.Gif));
            else
                ApngWriter.Write(frames, path);
        }
        else
        {
            using MagickImage image = Frame(0);
            if (source.EndsWith(".jpg"))
            {
                var exif = new ExifProfile();
                exif.SetValue(ExifTag.Artist, "Region test");
                exif.SetValue(ExifTag.GPSLatitudeRef, "N");
                exif.SetValue(ExifTag.GPSLatitude, [new Rational(23), new Rational(1), new Rational(2)]);
                image.SetProfile(exif);
                image.Quality = 98;
            }
            image.Write(path);
        }
        File.SetCreationTime(path, Created);
        File.SetLastWriteTime(path, Modified);
        return path;
    }

    private static MagickImage Frame(int index)
    {
        var image = new MagickImage("gradient:skyblue-darkgreen", new MagickReadSettings { Width = Width, Height = Height });
        new Drawables().FillColor(MagickColors.OrangeRed).Rectangle(10 + index * 20, 20, 30 + index * 20, 60).Draw(image);
        return image;
    }
}
