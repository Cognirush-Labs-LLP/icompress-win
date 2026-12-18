using Microsoft.Windows.AppLifecycle;
using Microsoft.Windows.Globalization;
using System.Globalization;

namespace miCompressor.core;

/// <summary>
/// The language of the app's text. Numbers and dates follow the Windows region instead.
/// </summary>
public static class AppLanguage
{
    private const string SettingsKey = "Language";

    /// <summary>
    /// The user's choice, such as "zh-Hans". Empty to use the Windows language.
    /// </summary>
    private static string Saved => AppSettingsManager.Get(SettingsKey, "")!;

    /// <summary>
    /// For the Language of the window's content and of each dialog, so that Chinese characters are drawn in a Chinese font.
    /// </summary>
    public static string Shown => CultureInfo.CurrentUICulture.Name;

    public static bool IsSaved(string language) => language == Saved;

    /// <summary>
    /// Call once at startup, before any text is read.
    /// </summary>
    public static void Apply()
    {
        string language = Saved;
        // WinUI's own texts, such as Copy and Paste.
        // A Store install: Windows keeps the last value across launches, so set it every time, empty included. The Windows App SDK's own version can't clear it.
        // Other installs: the value starts empty in each process and an empty one is refused.
        if (AppSettingsManager.LocalSettingsAccessible)
            Windows.Globalization.ApplicationLanguages.PrimaryLanguageOverride = language;
        else if (language != "")
            ApplicationLanguages.PrimaryLanguageOverride = language;
        if (language != "")
            CultureInfo.DefaultThreadCurrentUICulture = new CultureInfo(language);
    }

    /// <summary>
    /// Saves the language and restarts the app in it.
    /// </summary>
    public static void Change(string language)
    {
        if (IsSaved(language))
            return;

        AppSettingsManager.Set(SettingsKey, language);
        App.OutputSettingsInstance.SaveForFuture();
        AppInstance.Restart("");
    }
}
