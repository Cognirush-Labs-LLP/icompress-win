using miCompressor.core;
using miCompressor.ui.viewmodel;
using Microsoft.UI.Xaml.Controls;
using System;
using System.ComponentModel;
using System.Threading.Tasks;

namespace miCompressor.viewmodel
{
    /// <summary>
    /// ViewModel for MasterView to manage UI navigation.
    /// </summary>
    [WinRT.GeneratedBindableCustomProperty] // {Binding} through BindingProxy in FileTreeSelectionView
    public partial class MasterState : INotifyPropertyChanged
    {

        /// <summary>
        /// Comes from Static variable of App
        /// </summary>
        public FileStore FileStore { get; private set; }

        /// <summary>
        /// Comes from Static variable of App
        /// </summary>
        public OutputSettings OutputSettings { get; private set; }

        public CompressionViewModel CompressionViewModel { get; private set; }

        private bool showImageIconInFileSelectionTreeView = false;
        [AutoNotify] public partial bool ShowImageIconInFileSelectionTreeView { get; set; }

        private bool showImageIconInFileSelectionTreeViewWhenMouseHovers = false;
        [AutoNotify] public partial bool ShowImageIconInFileSelectionTreeViewWhenMouseHovers { get; set; }

        private bool showCompressionProgress = false;
        [AutoNotify] public partial bool ShowCompressionProgress { get; set; }

        private bool showPreview = false;
        [AutoNotify] public partial bool ShowPreview { get; set; }

        private bool showFilterOptions = true;
        [AutoNotify] public partial bool ShowFilterOptions { get; set; }

        private MediaFileInfo? selectedImageForPreview = null;
        [AutoNotify] public partial MediaFileInfo? SelectedImageForPreview { get; set; }

        /// <summary>
        /// True while the Edit screen is open. It sits over whichever screen opened it, so closing it returns there.
        /// </summary>
        private bool showEdit = false;
        [AutoNotify] public partial bool ShowEdit { get; set; }

        private MediaFileInfo? imageToEdit = null;
        [AutoNotify] public partial MediaFileInfo? ImageToEdit { get; set; }

        public bool ShowGalleryScreen => !ShowPreview && !ShowEdit;

        public bool ShowPreviewScreen => ShowPreview && !ShowEdit;

        private bool _isOpeningEdit = false;

        /// <summary>
        /// Opens the Edit screen, or explains why the image can't be edited.
        /// </summary>
        public async Task TryOpenEditAsync(MediaFileInfo media)
        {
            if (_isOpeningEdit)
                return;

            _isOpeningEdit = true;
            try
            {
                if (await Task.Run(() => ImageEditor.CanEdit(media.FilePath)))
                {
                    ImageToEdit = media;
                    ShowEdit = true;
                    return;
                }

                ContentDialog dialog = new()
                {
                    Title = Texts.EditNotPossible,
                    Content = Texts.EditNotPossibleMessage,
                    CloseButtonText = Texts.Ok,
                    Language = AppLanguage.Shown,
                    XamlRoot = App.MainWindow!.Content.XamlRoot
                };
                await dialog.ShowAsync();
            }
            finally
            {
                _isOpeningEdit = false;
            }
        }

        public Filter SelectionFilter = new();

        #region Microsoft Store Related Settings
        public bool IsOnMicrosoftStore => CodeConsts.IsForStoreDistribution;

        /// <summary>
        /// Rating link for the GitHub/SourceForge builds. The Store build rates in the Store instead (StoreRatingButton).
        /// </summary>
        public string SoftwareRatingLink => "https://alternativeto.net/software/mass-image-compressor/about/";

        #endregion

        /// <summary>
        /// Constructor initializes with `EmptyFilesView`
        /// </summary>
        public MasterState()
        {
            FileStore = new();
            OutputSettings = new();
            CompressionViewModel = new(FileStore, OutputSettings);

            ShowImageIconInFileSelectionTreeView = AppSettingsManager.Get<bool>("Visuals." + nameof(ShowImageIconInFileSelectionTreeView));
            ShowImageIconInFileSelectionTreeViewWhenMouseHovers = AppSettingsManager.Get<bool>("Visuals." + nameof(ShowImageIconInFileSelectionTreeViewWhenMouseHovers));
            showFilterOptions = AppSettingsManager.Get<bool>("Visuals." + nameof(ShowFilterOptions), true);

            this.PropertyChanged += MasterState_PropertyChanged;
            this.CompressionViewModel.PropertyChanged += CompressionViewModel_PropertyChanged;
            this.FileStore.PropertyChanged += FileStore_PropertyChanged;
            this.OutputSettings.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName != nameof(OutputSettings.Format))
                    return;
                OnPropertyChanged(nameof(IsIconOutput));
                OnPropertyChanged(nameof(MayOutputPng));
                if (IsIconOutput)
                    ShowPreview = false;
            };
        }

        /// <summary>
        /// Icon output has no preview and ignores quality, resize, watermark, metadata and file time settings, so the UI hides them.
        /// </summary>
        public bool IsIconOutput => OutputSettings.Format == OutputFormat.Ico;

        /// <summary>
        /// Keep Same writes PNG for PNG input (and for unsupported input when the default format is PNG), so the lossy PNG option applies only to these two.
        /// </summary>
        public bool MayOutputPng => OutputSettings.Format is OutputFormat.KeepSame or OutputFormat.Png;

        private void FileStore_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if(e.PropertyName == nameof(FileStore.SelectedPaths))
            {
                foreach (var selectedPath in FileStore.SelectedPaths)
                {
                    selectedPath.PropertyChanged -= SelectedPath_PropertyChanged;
                    selectedPath.PropertyChanged += SelectedPath_PropertyChanged;
                }
            }
        }

        private void SelectedPath_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if(e.PropertyName == nameof(SelectedPath.Files))
            {
                // A scan raises Files once per directory; its last Files, after ScanningForFiles is cleared, covers every file.
                SelectedPath? selectedPath = sender as SelectedPath;
                if (selectedPath == null || selectedPath.ScanningForFiles) return;

                foreach (var file in selectedPath.Files)
                    SelectionFilter.Apply(file);
            }
        }

        private void CompressionViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if(e.PropertyName == nameof(CompressionViewModel.CompressionInProgress))
            {
                if (CompressionViewModel.CompressionInProgress)
                    ShowCompressionProgress = true;
            }
        }

        private void MasterState_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(ShowPreview) || e.PropertyName == nameof(ShowEdit))
            {
                OnPropertyChanged(nameof(ShowGalleryScreen));
                OnPropertyChanged(nameof(ShowPreviewScreen));
            }

            if (e.PropertyName == nameof(ShowImageIconInFileSelectionTreeView))
                AppSettingsManager.Set("Visuals." + nameof(ShowImageIconInFileSelectionTreeView), showImageIconInFileSelectionTreeView);
            if (e.PropertyName == nameof(ShowImageIconInFileSelectionTreeViewWhenMouseHovers))
                AppSettingsManager.Set("Visuals." + nameof(ShowImageIconInFileSelectionTreeViewWhenMouseHovers), ShowImageIconInFileSelectionTreeViewWhenMouseHovers);
            if (e.PropertyName == nameof(ShowFilterOptions))
                AppSettingsManager.Set("Visuals." + nameof(ShowFilterOptions), ShowFilterOptions);
        }
    }
}
