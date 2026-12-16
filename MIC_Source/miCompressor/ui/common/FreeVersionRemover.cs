using miCompressor.core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.Win32;
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace miCompressor.ui;

/// <summary>
/// Store build only: offers to uninstall the free version that MIC_Setup.iss installed, so a customer who purchased isn't left with two apps.
/// Portable copies can't be found, because nothing registers them.
/// </summary>
internal static class FreeVersionRemover
{
    /// <summary>
    /// The AppId in MIC_Setup.iss plus Inno Setup's "_is1". The double }} is real: Inno Setup only unescapes {{, and every 4.x release registered it this way.
    /// That installer is always per user, so the entry is under HKEY_CURRENT_USER.
    /// </summary>
    private const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\{E589C232-B690-4416-B731-42E179FEFB60}}_is1";

    private const string KeepFreeVersionKey = "KeepFreeVersion";

    public static async Task OfferAsync(XamlRoot xamlRoot)
    {
        if (AppSettingsManager.Get<bool>(KeepFreeVersionKey)) return;

        string? uninstaller = FindUninstaller();
        if (uninstaller == null) return;

        string message = "You now have the Microsoft Store version, so you no longer need the free one. Uninstall it?\n\nYour images won't be touched. Settings saved in the free version will be removed.";
        while (true)
        {
            ContentDialog offer = new()
            {
                Title = "Free Version Found",
                Content = message,
                PrimaryButtonText = "Uninstall",
                SecondaryButtonText = "Keep Both",
                DefaultButton = ContentDialogButton.Primary,
                XamlRoot = xamlRoot
            };
            ContentDialogResult choice = await offer.ShowAsync();

            if (choice == ContentDialogResult.Secondary)
                AppSettingsManager.Set(KeepFreeVersionKey, true);
            if (choice != ContentDialogResult.Primary) return; // Esc: ask again at the next start

            if (!IsOpen(uninstaller)) break;
            message = "The free version is still open. Close it, then click Uninstall.";
        }

        if (await UninstallAsync(uninstaller))
        {
            // The uninstaller also deletes the "Send To" shortcut, which both versions share.
            await Task.Run(SendToIntegration.AddToSendTo);
            return;
        }

        ContentDialog failed = new()
        {
            Title = "Couldn't Uninstall the Free Version",
            Content = "You can remove it in Windows Settings, in the list of installed apps. It is the Mass Image Compressor with a version number in its name.",
            PrimaryButtonText = "Open Installed Apps",
            CloseButtonText = "Close",
            DefaultButton = ContentDialogButton.Primary,
            XamlRoot = xamlRoot
        };
        if (await failed.ShowAsync() == ContentDialogResult.Primary)
            await Windows.System.Launcher.LaunchUriAsync(new Uri("ms-settings:appsfeatures"));
    }

    /// <returns>Full path of the free version's uninstaller, or null if the free version isn't installed.</returns>
    private static string? FindUninstaller()
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(UninstallKey);
        string? path = (key?.GetValue("UninstallString") as string)?.Trim('"');
        return File.Exists(path) ? path : null;
    }

    private static bool IsOpen(string uninstaller)
    {
        string exePath = Path.Combine(Path.GetDirectoryName(uninstaller)!, "Mass Image Compressor.exe");
        return Process.GetProcessesByName("Mass Image Compressor")
            .Any(process => string.Equals(process.MainModule?.FileName, exePath, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Runs the uninstaller, which shows only its progress window.
    /// </summary>
    private static async Task<bool> UninstallAsync(string uninstaller)
    {
        Process.Start(uninstaller, "/SILENT /SUPPRESSMSGBOXES /NORESTART").Dispose();

        // The process started here exits early: it hands over to a temporary copy of itself, which deletes the "Send To" shortcut last.
        for (int i = 0; i < 120 && (File.Exists(uninstaller) || File.Exists(SendToIntegration.ShortcutPath)); i++)
            await Task.Delay(500);

        return !File.Exists(uninstaller);
    }
}
