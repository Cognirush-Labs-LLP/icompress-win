using miCompressor.core;
using miCompressor.ui.viewmodel;
using miCompressor.viewmodel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Input;
using Windows.System;
using Windows.UI;

namespace miCompressor.ui
{
    public sealed partial class CompressionProgress : UserControl
    {
        public CompressionViewModel vm => App.CurrentState.CompressionViewModel;
        public WarningHelper warningAndError => WarningHelper.Instance;
        public MasterState CurrentState => App.CurrentState;

        private bool canShowError = false;
        [AutoNotify] public partial bool CanShowError { get; set; }
        private bool canShowWarning = false;
        [AutoNotify] public partial bool CanShowWarning { get; set; }
        public bool CanShowGeneralInfo => !vm.CompressionInProgress && vm.TotalFilesFailedToCompress == 0 && vm.TotalFilesCancelled == 0 && vm.TotalFilesCompressed > 0;

        private bool HasPreCompressionWarnings => warningAndError.HasPreCompressionWarnings;
        private bool HasFileOverwritePreCompWarnings => warningAndError.HasFileOverwritePreCompWarnings;

        private OutputSettings OutputSettings => App.OutputSettingsInstance;

        private bool _showErrorView = false;
        public bool ShowErrorView
        {
            get => _showErrorView;
            set
            {
                if(_showErrorView != value)
                {
                    _showErrorView = value;
                    OnPropertyChanged(nameof(ShowErrorView));
                    OnPropertyChanged(nameof(ShowErrorOrWarningView));
                }
            }
        }

        private bool _showWarningView = false;
        public bool ShowWarningView
        {
            get => _showWarningView;
            set
            {
                if (_showWarningView != value)
                {
                    _showWarningView = value;
                    OnPropertyChanged(nameof(ShowWarningView));
                    OnPropertyChanged(nameof(ShowErrorOrWarningView));
                }
            }
        }

        public bool ShowErrorOrWarningView => ShowErrorView || ShowWarningView || warningAndError.HasPreCompressionWarnings;

        private string ErrorText => string.Format(Texts.Errors, warningAndError.ErrorCount);
        private string WarningText => string.Format(Texts.Warnings, warningAndError.WarningCount);


        private bool ShowBackButton => _showErrorView || _showWarningView || !vm.CompressionInProgress;

        private List<PieChartData> compressionProgressVisuals = new();
        [AutoNotify] public partial List<PieChartData> CompressionProgressVisuals { get; set; }

        public bool ShowOutputFolderLink
        {
            get
            {
                return App.OutputSettingsInstance.OutputLocationSettings == OutputLocationSetting.UserSpecificFolder
                    && Directory.Exists(App.OutputSettingsInstance.OutputFolder) && vm.CompressionInProgress == false;
            }
        }

        public CompressionProgress()
        {
            this.InitializeComponent();

            vm.PropertyChanged += CompressionVM_PropertyChanged;
            warningAndError.PropertyChanged += WarningAndError_PropertyChanged;
            this.PropertyChanged += CompressionProgress_PropertyChanged;
        }

        private void WarningAndError_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(WarningHelper.HasWarnings))
                CanShowWarning = WarningHelper.Instance.HasWarnings;
            if (e.PropertyName == nameof(WarningHelper.HasErrors))
                CanShowError = WarningHelper.Instance.HasErrors;

            if (e.PropertyName == nameof(WarningHelper.WarningCount))
                OnPropertyChanged(nameof(WarningText));
            if (e.PropertyName == nameof(WarningHelper.ErrorCount))
                OnPropertyChanged(nameof(ErrorText));

            OnPropertyChanged(nameof(ShowBackButton));
            OnPropertyChanged(nameof(ShowErrorOrWarningView));
            OnPropertyChanged(nameof(HasPreCompressionWarnings));
            OnPropertyChanged(nameof(HasFileOverwritePreCompWarnings));
        }

        private void CompressionProgress_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(CompressionProgress.ShowErrorView) || e.PropertyName == nameof(CompressionProgress.ShowWarningView))
            {
                OnPropertyChanged(nameof(ShowBackButton));
                OnPropertyChanged(nameof(ShowErrorOrWarningView));
                OnPropertyChanged(nameof(HasPreCompressionWarnings));
                OnPropertyChanged(nameof(HasFileOverwritePreCompWarnings));
                OnPropertyChanged(nameof(CanShowGeneralInfo));
            }
        }

        private void CompressionVM_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if(e.PropertyName != nameof(CompressionViewModel.TimeToShow))
            {
                var remaining = vm.TotalFilesToCompress - vm.TotalFilesCompressed - vm.TotalFilesFailedToCompress - vm.TotalFilesCancelled;

                CompressionProgressVisuals = new()
                {
                    new() { Label=Texts.Remaining, Value=remaining, Color = Color.FromArgb(255, 217, 217, 92) },
                    new() { Label=Texts.Processed, Value=vm.TotalFilesCompressed, Color = Color.FromArgb(255, 92, 184, 92) },
                    new() { Label=Texts.Failed, Value=vm.TotalFilesFailedToCompress, Color = Color.FromArgb(255,  217, 92, 108) },
                    new() { Label=Texts.Cancelled, Value= vm.TotalFilesCancelled, Color = Color.FromArgb(255,  92, 128, 217) },
                };

                OnPropertyChanged(nameof(ShowOutputFolderLink));
                OnPropertyChanged(nameof(ShowBackButton));
                OnPropertyChanged(nameof(ShowErrorOrWarningView));
                OnPropertyChanged(nameof(HasPreCompressionWarnings));
                OnPropertyChanged(nameof(HasFileOverwritePreCompWarnings));
                OnPropertyChanged(nameof(CanShowError));
                OnPropertyChanged(nameof(CanShowWarning));
                OnPropertyChanged(nameof(CanShowGeneralInfo));
            }         
        }

        private async void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            CancelButton.Label = Texts.Canceling;
            if (ShowErrorView)
                ShowErrorView = false;
            else if (ShowWarningView)
                ShowWarningView = false;
            else
                vm.CancelCompression();
        }

        private async void BackButton_Click(object sender, RoutedEventArgs e)
        {
            if (ShowWarningView || ShowErrorView)
            {
                ShowWarningView = false;
                ShowErrorView = false;
            }
            else
            {
                App.CurrentState.ShowCompressionProgress = false;
                CancelButton.Label = Texts.Cancel;
            }
        }


        private async void CompressDespiteWarnings_Click(object sender, RoutedEventArgs e)
        {
            vm.OverridePreCompressionWarningsAndStartCompression();
            OnPropertyChanged(nameof(HasPreCompressionWarnings));
            OnPropertyChanged(nameof(HasFileOverwritePreCompWarnings));
            OnPropertyChanged(nameof(ShowErrorOrWarningView));            
        }

        private async void CancelCompression_Click(object sender, RoutedEventArgs e)
        {
            vm.CancelAsPreCompressionWarnings();
            App.CurrentState.ShowCompressionProgress = false;
            OnPropertyChanged(nameof(HasPreCompressionWarnings));
            OnPropertyChanged(nameof(HasFileOverwritePreCompWarnings));
        }

        private async void OpenOutputFolderButton_Click(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
        {
            if (App.OutputSettingsInstance.OutputFolder != null && Directory.Exists(App.OutputSettingsInstance.OutputFolder))
            {
                await Launcher.LaunchFolderPathAsync(App.OutputSettingsInstance.OutputFolder);
            }
        }

        protected ICommand ShowWarningCommand => new RelayCommand<object>(param =>
        {
            ShowWarningView = true;
            OnPropertyChanged(nameof(ShowBackButton));
        });

        protected ICommand ShowErrorCommand => new RelayCommand<object>(param =>
        {
            ShowErrorView = true;
            OnPropertyChanged(nameof(ShowBackButton));
        });

        private async void StoreRatingButton_Click(object sender, RoutedEventArgs e)
        {
            var uri = new Uri("ms-windows-store://review/?ProductId=9NF6R54S63L3");
            await Windows.System.Launcher.LaunchUriAsync(uri);
        }

        private async void PurchaseButton_Click(Microsoft.UI.Xaml.Documents.Hyperlink sender, Microsoft.UI.Xaml.Documents.HyperlinkClickEventArgs args)
        {
            var uri = new Uri("ms-windows-store://pdp/?productid=9NF6R54S63L3&cid=mic");
            await Windows.System.Launcher.LaunchUriAsync(uri);
        }

        private async void GithubStar_Click(Microsoft.UI.Xaml.Documents.Hyperlink sender, Microsoft.UI.Xaml.Documents.HyperlinkClickEventArgs args)
        {
            var uri = new Uri("https://github.com/Cognirush-Labs-LLP/icompress-win");
            await Windows.System.Launcher.LaunchUriAsync(uri);
        }

        private async void CheckBox_Click(object sender, RoutedEventArgs e)
        {
            await vm.RetryAndStartCompression();
        }
    }
}
