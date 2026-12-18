using miCompressor.viewmodel;
using miCompressor.core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System;
using System.IO;
using System.Threading.Tasks;

namespace miCompressor.ui;

public sealed partial class RightPanelView : UserControl
{
    public MasterState CurrentState => App.CurrentState;

    public RightPanelView()
    {
        this.InitializeComponent();
    }
    private async void CompressAllButton_Click(object sender, RoutedEventArgs e)
    {
        CurrentState.ShowPreview = false;
        (bool good, string error) = CurrentState.CompressionViewModel.CheckSettingsCondition();
        if (!good)
        {
            if (CurrentState.OutputSettings.OutputLocationSettings == core.OutputLocationSetting.UserSpecificFolder)
            {
                var dialog = new ContentDialog
                {
                    Title = Texts.SelectOutputFolder,
                    Content = Texts.SelectOutputFolderMessage,
                    PrimaryButtonText = Texts.SelectOutputFolder,
                    CloseButtonText = Texts.Cancel,
                    DefaultButton = ContentDialogButton.Primary,
                    Language = AppLanguage.Shown,
                    XamlRoot = ((FrameworkElement)this.Content).XamlRoot
                };

                var result = await dialog.ShowAsync();

                if (result == ContentDialogResult.Primary)
                {
                    string? selectedFolderPath = await FolderPickerHelper.PickFolderAsync(App.MainWindow!);
                    if (selectedFolderPath != null && Directory.Exists(selectedFolderPath))
                    {
                        CurrentState.OutputSettings.OutputLocationSettings = core.OutputLocationSetting.UserSpecificFolder;
                        CurrentState.OutputSettings.OutputFolder = selectedFolderPath.Trim();
                    }
                    else
                        return;
                }
                else
                {
                    return;
                }
            }
            else
            {
                await ShowOutputFolderSettingError(error);
                return;
            }
        }

        (bool alreadyInProgress, bool nothingToCompres) = await CurrentState.CompressionViewModel.StartCompression();

        if (nothingToCompres)
            ShowNothingToCompressMessageDialog();
    }

    private static async Task ShowNothingToCompressMessageDialog()
    {
        ContentDialog dialog = new()
        {
            Title = Texts.NothingToCompress,
            Content = Texts.NothingToCompressMessage,
            CloseButtonText = Texts.Ok,
            Language = AppLanguage.Shown,
            XamlRoot = App.MainWindow!.Content.XamlRoot
        };

        await dialog.ShowAsync();
    }

    private static async Task ShowOutputFolderSettingError(string ErrorText)
    {
        ContentDialog dialog = new()
        {
            Title = Texts.OutputSettingError,
            Content = ErrorText,
            CloseButtonText = Texts.Ok,
            Language = AppLanguage.Shown,
            XamlRoot = App.MainWindow!.Content.XamlRoot
        };

        await dialog.ShowAsync();
    }
}
