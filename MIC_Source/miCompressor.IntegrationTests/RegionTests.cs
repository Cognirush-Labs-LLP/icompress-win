using ImageMagick;
using miCompressor.core;
using miCompressor.ui;
using System.Globalization;

namespace miCompressor.IntegrationTests;

/// <summary>
/// The Windows region decides the decimal separator, the calendar, and in Turkish even the lower case of "I". None of that may change what the app does,
/// only how it shows numbers.
/// </summary>
[Collection("Image compression")]
public class RegionTests : IDisposable
{
    private readonly CultureInfo _before = CultureInfo.CurrentCulture;
    private readonly string _root = Directory.CreateTempSubdirectory("mic-region-").FullName;

    public void Dispose()
    {
        CultureInfo.CurrentCulture = _before;
        Directory.Delete(_root, recursive: true);
    }

    public static TheoryData<string> Regions => ["en-US", "de-DE", "fr-FR", "ru-RU", "pl-PL", "tr-TR", "fi-FI", "th-TH", "ja-JP", "zh-CN"];

    [Theory]
    [MemberData(nameof(Regions))]
    public void WatermarkPreviewSize_IsTheSameInEveryRegion(string region)
    {
        CultureInfo.CurrentCulture = new CultureInfo(region);

        Assert.Equal(100.0, new PercentageConverter().Convert(200.0, typeof(double), "0.5", region));
    }

    [Theory]
    [MemberData(nameof(Regions))]
    public async Task UpperCaseExtensions_AreFound(string region)
    {
        CultureInfo.CurrentCulture = new CultureInfo(region);
        using (var image = new MagickImage(MagickColors.SkyBlue, 32, 24))
        {
            image.Write(Path.Combine(_root, "a.GIF"), MagickFormat.Gif);
            image.Write(Path.Combine(_root, "b.TIF"), MagickFormat.Tiff);
            image.Write(Path.Combine(_root, "c.AVIF"), MagickFormat.Avif);
        }

        var folder = new FileStore();
        folder.Enqueue(_root);
        await TestFileHelper.WaitUntil(() => folder.GetAllFiles.Count() == 3, TimeSpan.FromSeconds(5));

        var file = new FileStore();
        file.Enqueue(Path.Combine(_root, "a.GIF"));
        await TestFileHelper.WaitUntil(() => file.GetAllFiles.Count() == 1, TimeSpan.FromSeconds(5));
    }

    [Theory]
    [MemberData(nameof(Regions))]
    public void NameFilters_IgnoreCaseTheSameWay(string region)
    {
        CultureInfo.CurrentCulture = new CultureInfo(region);

        Assert.True(CustomGlobFilter.MatchesAnyGlob("IMG_1.TIFF", "img*.{gif,tiff}"));

        string path = Path.Combine(_root, "IMG_1.TIF");
        File.WriteAllBytes(path, []);
        var filter = new Filter { ApplyNameRegexFilter = true, NameRegex = "^img_\\d\\.tif$" };
        var media = new MediaFileInfo(_root, new FileInfo(path));
        filter.Apply(media);
        Assert.False(media.ExcludeAndShow || media.ExcludeAndHide);
    }

    [Theory]
    [InlineData("en-US", "1.5 MB")]
    [InlineData("de-DE", "1,5 MB")]
    [InlineData("ru-RU", "1,5 MB")]
    [InlineData("ja-JP", "1.5 MB")]
    public void FileSizes_UseTheRegionsDecimalSeparator(string region, string expected)
    {
        CultureInfo.CurrentCulture = new CultureInfo(region);

        Assert.Equal(expected, HumanReadable.FileSize(3 * 512 * 1024));
    }

    [Theory]
    [InlineData("en-US", "1.5")]
    [InlineData("de-DE", "1,5")]
    public void FilterSummary_UsesTheRegionsDecimalSeparator(string region, string expected)
    {
        CultureInfo.CurrentCulture = new CultureInfo(region);

        var filter = new Filter { ApplySizeFilter = true, FileSizeValue = 1.5, FileSizeUnit = FileSizeUnit.MB };

        Assert.Contains($" {expected} MB", filter.BuildFilterSummary());
    }

    [Theory]
    [InlineData("en-US", "66.66", 66.66)]
    [InlineData("en-US", "66,66", 66.66)]
    [InlineData("de-DE", "66.66", 66.66)]
    [InlineData("de-DE", "66,66", 66.66)]
    [InlineData("de-DE", "66.666", 66.666)]
    [InlineData("ru-RU", "66.66", 66.66)]
    [InlineData("ru-RU", "66,666", 66.666)]
    [InlineData("ja-JP", " 8.5 ", 8.5)]
    [InlineData("de-DE", "50", 50.0)]
    [InlineData("de-DE", "-5", -5.0)]
    [InlineData("de-DE", ",5", 0.5)]
    [InlineData("en-US", "5.", 5.0)]
    [InlineData("en-US", "abc", null)]
    [InlineData("en-US", "", null)]
    [InlineData("en-US", "1e3", null)]
    public void DecimalBoxes_ReadBothSeparators(string region, string text, double? expected)
    {
        CultureInfo.CurrentCulture = new CultureInfo(region);

        Assert.Equal(expected, RegionNumberFormatter.Decimals.ParseDouble(text));
    }

    [Theory]
    [InlineData("en-US", "1,920", 1920.0)]
    [InlineData("en-US", "1.920", 1.92)]
    [InlineData("de-DE", "1.920", 1920.0)]
    [InlineData("de-DE", "1,920", 1.92)]
    [InlineData("de-DE", "1.5", 1.5)]
    [InlineData("de-DE", "1.234.567,5", 1234567.5)]
    [InlineData("en-US", "1,234,567", 1234567.0)]
    [InlineData("fr-FR", "1\u202f920", 1920.0)]
    [InlineData("ru-RU", "1\u00a0920,5", 1920.5)]
    [InlineData("ru-RU", "1.5", 1.5)]
    public void PixelAndFileSizeBoxes_ReadThousands(string region, string text, double expected)
    {
        CultureInfo.CurrentCulture = new CultureInfo(region);

        Assert.Equal(expected, RegionNumberFormatter.Thousands.ParseDouble(text));
    }

    [Theory]
    [MemberData(nameof(Regions))]
    public void NumberBoxes_ReadBackWhatTheyShow(string region)
    {
        CultureInfo.CurrentCulture = new CultureInfo(region);

        foreach (double value in new[] { 0.08, 1.125, 33.333, 66.666, 100, 1920, 12345.5 })
        {
            Assert.Equal(value, RegionNumberFormatter.Decimals.ParseDouble(RegionNumberFormatter.Decimals.FormatDouble(value)));
            Assert.Equal(value, RegionNumberFormatter.Thousands.ParseDouble(RegionNumberFormatter.Thousands.FormatDouble(value)));
        }
    }

    [Theory]
    [InlineData("de-DE", "en-US")]
    [InlineData("en-US", "ru-RU")]
    [InlineData("ar-SA", "th-TH")]
    public void SettingsSavedInOneRegion_LoadInAnother(string savedIn, string loadedIn)
    {
        CultureInfo.CurrentCulture = new CultureInfo(savedIn);
        string json = SettingsJsonContext.Serialize(new OutputSettings { PercentageOfLongEdge = 66.666, PrintDimension = new PrintDimension(8.5, 6.25, 0.15) });

        CultureInfo.CurrentCulture = new CultureInfo(loadedIn);
        OutputSettings loaded = SettingsJsonContext.Deserialize<OutputSettings>(json)!;

        Assert.Equal(66.666, loaded.PercentageOfLongEdge);
        Assert.Equal(8.5, loaded.PrintDimension.LongEdgeInInch);
        Assert.Equal(6.25, loaded.PrintDimension.ShortEdgeInInch);
        Assert.Equal(0.15, loaded.PrintDimension.Margin);
    }

    [Theory]
    [MemberData(nameof(Regions))]
    public async Task CapitalExtensionCompresses_AndKeepsItsDates(string region)
    {
        CultureInfo.CurrentCulture = new CultureInfo(region);
        DateTime created = new(2019, 3, 4, 5, 6, 7), modified = new(2020, 8, 9, 10, 11, 12);
        string path = Path.Combine(_root, "INPUT.TIF");
        using (var image = new MagickImage("gradient:skyblue-darkgreen", new MagickReadSettings { Width = 64, Height = 48 }))
            image.Write(path, MagickFormat.Tiff);
        File.SetCreationTime(path, created);
        File.SetLastWriteTime(path, modified);
        var media = new MediaFileInfo(_root, new FileInfo(path));
        await TestFileHelper.WaitUntil(() => media.Width == 64, TimeSpan.FromSeconds(5));
        var settings = new OutputSettings
        {
            Format = OutputFormat.Jpg,
            RetainDateTime = true,
            DimensionStrategy = DimensionReductionStrategy.Percentage,
            PercentageOfLongEdge = 50,
        };

        string output = await new ImageCompressor().ProcessSingleFileAsync(media, multipleSelectPaths: false, settings, forPreview: false);

        using var result = new MagickImage(output);
        Assert.Equal(32u, result.Width);
        Assert.Equal(created, File.GetCreationTime(output));
        Assert.Equal(modified, File.GetLastWriteTime(output));
    }
}
