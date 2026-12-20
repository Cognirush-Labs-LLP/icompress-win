using miCompressor.core;
using System.Globalization;
using System.Reflection;
using System.Resources;
using System.Text.RegularExpressions;
using Xunit.Abstractions;

namespace miCompressor.IntegrationTests;

/// <summary>
/// The app's texts and their translations. Add a new language to <see cref="Languages"/>.
/// </summary>
public class TextsTests(ITestOutputHelper output)
{
    private static readonly ResourceManager s_resources = new(typeof(Texts));
    private static readonly string[] s_keys = [.. typeof(Texts).GetProperties(BindingFlags.Public | BindingFlags.Static).Select(p => p.Name)];

    public static TheoryData<string> Languages => ["zh-Hans", "ja", "de", "fr", "ru", "pt-BR"];

    /// <summary>Only what the language's own file holds, without falling back to English.</summary>
    private static Dictionary<string, string> TextsOf(CultureInfo language) =>
        s_resources.GetResourceSet(language, createIfNotExists: true, tryParents: false)!
            .Cast<System.Collections.DictionaryEntry>().ToDictionary(e => (string)e.Key, e => (string)e.Value!);

    private static string Shown(string language, Func<string> text)
    {
        CultureInfo before = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = new CultureInfo(language);
        try { return text(); }
        finally { CultureInfo.CurrentUICulture = before; }
    }

    [Fact]
    public void EveryText_IsInEnglish() => Assert.Equal(s_keys.Order(), TextsOf(CultureInfo.InvariantCulture).Keys.Order());

    [Theory]
    [MemberData(nameof(Languages))]
    public void Translation_MatchesTheEnglishTexts(string language)
    {
        var english = TextsOf(CultureInfo.InvariantCulture);
        var translated = TextsOf(new CultureInfo(language));

        Assert.Empty(translated.Keys.Except(s_keys));
        foreach ((string key, string text) in translated)
        {
            Assert.False(string.IsNullOrWhiteSpace(text), key);
            // string.Format throws on a placeholder that the app gives no value for.
            Assert.True(Placeholders(text).SetEquals(Placeholders(english[key])), $"{key}: \"{english[key]}\" and \"{text}\" have different placeholders");
        }

        output.WriteLine($"Still shown in English in {language}: {string.Join(", ", s_keys.Except(translated.Keys))}");
    }

    private static HashSet<string> Placeholders(string text) => [.. Regex.Matches(text, @"\{[^}]*\}?|\}").Select(m => m.Value)];

    [Theory]
    [InlineData("en-US", "English")]
    [InlineData("zh-Hans", "简体中文")]
    [InlineData("zh-CN", "简体中文")]
    [InlineData("zh-SG", "简体中文")]
    [InlineData("ja", "日本語")]
    [InlineData("ja-JP", "日本語")]
    [InlineData("zh-TW", "English")]
    [InlineData("de", "Deutsch")]
    [InlineData("de-DE", "Deutsch")]
    [InlineData("de-AT", "Deutsch")]
    [InlineData("de-CH", "Deutsch")]
    [InlineData("fr", "Français")]
    [InlineData("fr-FR", "Français")]
    [InlineData("fr-CA", "Français")]
    [InlineData("fr-CH", "Français")]
    [InlineData("fr-BE", "Français")]
    [InlineData("ru", "Русский")]
    [InlineData("ru-RU", "Русский")]
    [InlineData("pt-BR", "Português (Brasil)")]
    [InlineData("pt-PT", "English")]
    [InlineData("es-ES", "English")]
    public void WindowsLanguage_PicksTheClosestTranslationOrEnglish(string windowsLanguage, string expected) =>
        Assert.Equal(expected, Shown(windowsLanguage, () => Texts.LanguageName));

    [Fact]
    public void TextMissingEverywhere_ShowsItsKey()
    {
        MethodInfo get = typeof(Texts).GetMethod("Get", BindingFlags.NonPublic | BindingFlags.Static)!;

        Assert.Equal("NoSuchText", Shown("zh-Hans", () => (string)get.Invoke(null, ["NoSuchText"])!));
    }

    [Fact]
    public void Numbers_FollowTheRegionAndNotTheLanguage()
    {
        CultureInfo before = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("de-DE");
        try
        {
            var filter = new Filter { ApplySizeFilter = true, FileSizeValue = 1.5 };

            Assert.Contains("文件大小 大于 1,5", Shown("zh-Hans", filter.BuildFilterSummary));
        }
        finally { CultureInfo.CurrentCulture = before; }
    }
}
