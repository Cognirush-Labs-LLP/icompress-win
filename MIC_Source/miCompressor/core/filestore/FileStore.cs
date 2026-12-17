using ImageMagick;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace miCompressor.core
{
    /// <summary>
    /// Represents the result of attempting to add a path.
    /// </summary>
    public enum PathAddedResult
    {
        Success,
        AlreadyExists,
        InvalidPath
    }

    /// <summary>
    /// Represents a selected file or directory path that can be scanned for media files.
    /// </summary>
    public partial class SelectedPath : ObservableBase
    {
        /// <summary>
        /// The absolute path of the selected file or directory.
        /// </summary>
        public string Path { get; }


        /// <summary>
        /// Returns the file name if the path is a file, otherwise returns the directory name.
        /// </summary>
        public string DisplayName => IsDirectory ? new DirectoryInfo(Path).Name : System.IO.Path.GetFileName(Path);

        /// <summary>
        /// <see cref="DisplayName"/>, shortened if it's too long for the row it's shown on.
        /// </summary>
        public string DisplayNameToShow => HumanReadable.MiddleEllipsis(DisplayName);

        /// <summary>
        /// Indicates whether the selected path is a directory.
        /// </summary>
        public bool IsDirectory { get; }

        /// <summary>
        /// Indicates whether the directory is currently being scanned.
        /// Automatically notifies UI when changed.
        /// </summary>
        private bool scanningForFiles = false;
        [AutoNotify] public partial bool ScanningForFiles { get; set; }

        /// <summary>
        /// Determines whether subdirectories should be included in the scan.
        /// Changing this property triggers a new scan.
        /// </summary>
        public bool IncludeSubDirectories
        {
            get => GetProperty<bool>();
            set
            {
                SetProperty(value, (_, _) =>
                {
                    ChangeToIncludeSubDirectories(value);
                });
            }
        }

        private CancellationTokenSource? _cancellationTokenSource;

        /// <summary>
        /// Raised when a scan ends with <see cref="Files"/> complete. Not raised for a cancelled scan, even though it clears <see cref="ScanningForFiles"/>.
        /// </summary>
        public event EventHandler? ScanFinished;

        /// <summary>
        /// Compares split file paths the way the gallery lists them: at each level folders come before files, and then by name.
        /// </summary>
        private static readonly Comparer<string[]> s_galleryOrder = Comparer<string[]>.Create((a, b) =>
        {
            for (int i = 0; i < a.Length && i < b.Length; i++)
            {
                bool aIsFile = i == a.Length - 1;
                bool bIsFile = i == b.Length - 1;
                if (aIsFile != bIsFile)
                    return aIsFile ? 1 : -1;

                int byName = string.Compare(a[i], b[i]);
                if (byName != 0)
                    return byName;
            }
            return a.Length - b.Length;
        });

        private List<MediaFileInfo>? _filesInGalleryOrder;

        /// <summary>
        /// The files in the order the gallery shows them, as a scan finds them in no particular order. Sorted once per scan, as that takes about a second for 100,000 files.
        /// Null from the moment a scan empties the list until a scan completes it, which unlike <see cref="ScanningForFiles"/> a cancelled scan can't change.
        /// </summary>
        public IReadOnlyList<MediaFileInfo>? FilesInGalleryOrder
        {
            get
            {
                using (_lockForFiles.ReadLock())
                    return _filesInGalleryOrder;
            }
        }

        /// <summary>
        /// A read-only list of media files found in the selected path.
        /// </summary>
        public IEnumerable<MediaFileInfo> Files
        {
            get
            {
                using (_lockForFiles.ReadLock())
                    return _files.ToList().AsEnumerable();
            }
        }

        public int FileCount
        {
            get
            {
                using (_lockForFiles.ReadLock())
                    return _files.Count;
            }
        }


        /// <summary>
        /// Useful in UI when selected path is a file and not a directory.
        /// </summary>
        public MediaFileInfo? FirstFile => Files.FirstOrDefault();

        private List<MediaFileInfo> _files = new List<MediaFileInfo>();
        private readonly ReaderWriterLockSlim _lockForFiles = new ReaderWriterLockSlim();
        private readonly object _lockForScannerThread = new();

        /// <summary>
        /// Initializes a new instance of the <see cref="SelectedPath"/> class.
        /// </summary>
        /// <param name="path">The file or directory path.</param>
        /// <param name="includeSubDirectories">Specifies whether to scan subdirectories.</param>
        public SelectedPath(string path, bool includeSubDirectories)
        {
            if (string.IsNullOrWhiteSpace(path) || (!File.Exists(path) && !Directory.Exists(path)))
                throw new ArgumentException("Invalid path.", nameof(path));

            Path = path;
            IsDirectory = Directory.Exists(path);
            this.IncludeSubDirectories = includeSubDirectories;

            //ScanForMediaFiles().ConfigureAwait(false);
        }

        /// <summary>
        /// Changes the settings to include or exclude sub-directories. Make sure UI looks for `ScanningForFiles` and disable the toggle control to avoid inconsistency. 
        /// </summary>
        /// <param name="includeSubDirectories"></param>
        public void ChangeToIncludeSubDirectories(bool includeSubDirectories)
        {
            this.IncludeSubDirectories = includeSubDirectories;
            _ = Task.Run(async () =>
            {
                try
                {
                    await ScanForMediaFiles().ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Error: {ex.Message}");
                }
            });
        }

        /// <summary>
        /// Cancels the ongoing file scanning operation, it may take some time to cancel the operation.
        /// Should be called before changing the include subdirectories setting and before removing the path from the store.
        /// </summary>
        public void CancelScanning()
        {
            _cancellationTokenSource?.Cancel();
        }

        /// <summary>
        /// Scans the directory asynchronously and updates the file list.
        /// Only files with supported extensions are included.
        /// </summary>
        private async Task ScanForMediaFiles()
        {
            CancelScanning();
            _cancellationTokenSource = new CancellationTokenSource();
            CancellationToken cancellationToken = _cancellationTokenSource.Token;

            ScanningForFiles = true;
            try
            {
                string basePath = Path;
                if (File.Exists(basePath) &&
                CodeConsts.SupportedInputExtensions.Contains(System.IO.Path.GetExtension(basePath).TrimStart('.').ToLowerInvariant())) // if file, just at it as supported input file. 
                {
                    using (_lockForFiles.WriteLock())
                    {
                        ClearFiles();
                        _files.Add(new MediaFileInfo(basePath, new FileInfo(basePath)));
                    }
                    SortFilesInGalleryOrder();
                    OnPropertyChanged(nameof(Files));
                    OnPropertyChanged(nameof(FileCount));
                    OnPropertyChanged(nameof(FirstFile));
                }
                else
                {
                    await Task.Run(() =>
                    {
                        lock (_lockForScannerThread)
                        {
                            using (_lockForFiles.WriteLock())
                            {
                                ClearFiles();
                            }
                            OnPropertyChanged(nameof(Files));
                            OnPropertyChanged(nameof(FileCount));
                            PopulateAllFilesForSupportedExtension(CodeConsts.SupportedInputExtensionsWithDot, Path, IncludeSubDirectories, cancellationToken);
                            if (!cancellationToken.IsCancellationRequested)
                                SortFilesInGalleryOrder();
                        }
                    }, cancellationToken);
                }
            }
            catch (OperationCanceledException)
            {
                System.Diagnostics.Debug.WriteLine("File scanning was canceled.");
            }
            finally
            {
                ScanningForFiles = false;
                OnPropertyChanged(nameof(Files));
                OnPropertyChanged(nameof(FileCount));
                if (!cancellationToken.IsCancellationRequested)
                    ScanFinished?.Invoke(this, EventArgs.Empty);
            }
        }

        private void ClearFiles()
        {
            foreach (var file in _files)
                file.Cleanup();
            _files.Clear();
            _filesInGalleryOrder = null;
        }

        private void SortFilesInGalleryOrder()
        {
            List<MediaFileInfo> sorted = Files.OrderBy(file => file.FilePath.Split(System.IO.Path.DirectorySeparatorChar, System.IO.Path.AltDirectorySeparatorChar), s_galleryOrder).ToList();
            using (_lockForFiles.WriteLock())
                _filesInGalleryOrder = sorted;
        }

        /// <summary>
        /// Scans `selectedDirectory`, and its sub-directories if asked, one directory at a time, adding each directory's files as a batch.
        /// Directories are walked in one loop, not in nested parallel loops: those block a pool thread per directory level, and a deep tree starved the thread pool for minutes.
        /// </summary>
        /// <param name="supportedInputExtensions">Small cased extensions with preceding "." e.g., [".jpg", ".png"]</param>
        /// <param name="selectedDirectory">Path selected by the user to search the images within</param>
        /// <param name="includeSubDir">Should search directories within `selectedDirectory` or not</param>
        /// <param name="cancellationToken">Token to cancel the ongoing operation</param>
        private void PopulateAllFilesForSupportedExtension(HashSet<string> supportedInputExtensions, string selectedDirectory, bool includeSubDir, CancellationToken cancellationToken)
        {
            DirectoryInfo root = new DirectoryInfo(selectedDirectory);
            IEnumerable<DirectoryInfo> directories = [root];
            if (includeSubDir)
                directories = directories.Concat(root.EnumerateDirectories("*", new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = 0 }));

            try
            {
                foreach (DirectoryInfo di in directories)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    AddFilesOfDirectory(supportedInputExtensions, di, selectedDirectory, cancellationToken);
                }
            }
            catch (OperationCanceledException)
            {
                System.Diagnostics.Debug.WriteLine($"Cancellation requested while scanning directory: {selectedDirectory}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error while listing directories of: {selectedDirectory}. Error: {ex.Message}");
            }
        }

        private void AddFilesOfDirectory(HashSet<string> supportedInputExtensions, DirectoryInfo di, string originalSelectedDirectory, CancellationToken cancellationToken)
        {
            try
            {
                var fiArr = di.GetFiles("*.*", SearchOption.TopDirectoryOnly)
                             .Where(file => supportedInputExtensions.Contains(file.Extension.ToLowerInvariant()));
                                
                try
                {
                    int dop = Math.Max(2, Environment.ProcessorCount);
                    var newFiles = fiArr
                        .AsParallel()
                        .WithDegreeOfParallelism(dop)
                        .Select(file =>
                        {
                            cancellationToken.ThrowIfCancellationRequested();
                            return new MediaFileInfo(originalSelectedDirectory, file);
                        })
                        .ToList();

                    if (newFiles.Any())
                    {
                        using (_lockForFiles.WriteLock())
                        {
                            _files.AddRange(newFiles);
                        }
                        OnPropertyChanged(nameof(Files));
                        OnPropertyChanged(nameof(FileCount));
                    }
                }
                catch (AggregateException ae)
                {
                    /*foreach (var e in ae.Flatten().InnerExceptions)
                        Debug.WriteLine(e); */
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error while scanning directory: {di.FullName}. Error: {ex.Message}");
            }
        }

        public void Cleanup()
        {
            this.PropertyChanged = null;
            
            foreach (var file in _files)
                file.Cleanup();
        }

        ~SelectedPath()
        {
            _cancellationTokenSource?.Dispose();
        }
    }

    /// <summary>
    /// Manages a thread-safe collection of selected file paths.
    /// </summary>
    public partial class FileStore : ObservableBase
    {
        private readonly List<SelectedPath> _store = new();
        private readonly ObservableCollection<SelectedPath> _uiStore = new(); // UI-friendly ObservableCollection

        private readonly ReaderWriterLockSlim _lock = new(LockRecursionPolicy.SupportsRecursion);
        private readonly object _uiStoreLock = new(); //plain simle lock for observable collection for UI. Optimization not required.

        public FileStore()
        {
            ImageEditStore.Changed += NotifyFileOfEditChange;
        }

        /// <summary>
        /// One file can have many objects, and each one's row shows whether it is edited.
        /// </summary>
        private void NotifyFileOfEditChange(string filePath)
        {
            using (_lock.ReadLock())
            {
                foreach (SelectedPath selectedPath in _store)
                {
                    foreach (MediaFileInfo file in selectedPath.Files)
                    {
                        if (file.FilePath.Equals(filePath, StringComparison.OrdinalIgnoreCase))
                            file.NotifyEditChanged();
                    }
                }
            }
        }


        /// <summary>
        /// Retrieves a thread-safe read-only collection of selected paths.
        /// </summary>
        /*public IReadOnlyCollection<SelectedPath> SelectedPaths
        {
            get
            {
                using (_lock.ReadLock())
                    return _store.AsReadOnly();
            }
        }*/
        public ObservableCollection<SelectedPath> SelectedPaths => _uiStore;

        /// <summary>
        /// Retrieves all unique media files across selected paths.
        /// </summary>
        /// <remarks>This is dynamically created list, be mindful and cache for multiple access. </remarks>
        public IEnumerable<MediaFileInfo> GetAllFiles
        {
            get
            {
                int totalWaitMs = 0;

                IReadOnlyCollection<SelectedPath> tempSelectedPathList;
                using (_lock.ReadLock())
                    tempSelectedPathList = _store.AsReadOnly();

                while (tempSelectedPathList.Any(selection => selection.ScanningForFiles) && totalWaitMs < 10 * 1000) //wait for scanning to finish, max 10 seconds
                {
                    Thread.Sleep(10);
                    totalWaitMs += 10;
                }

                using (_lock.ReadLock())
                    return _store.SelectMany(sp => sp.Files).DistinctBy(media => media.FileToCompress.FullName).ToList().AsEnumerable();
            }
        }

        /// <summary>
        /// Retrieves all media files of each selected path, in the order the gallery shows them.
        /// </summary>
        /// <remarks>This is dynamically created list, be mindful and cache for multiple access. </remarks>
        public IEnumerable<MediaFileInfo> GetAllFilesIncludingDuplicates
        {
            get
            {
                int totalWaitMs = 0;

                IReadOnlyCollection<SelectedPath> tempSelectedPathList;
                using (_lock.ReadLock())
                    tempSelectedPathList = _store.AsReadOnly();

                while (tempSelectedPathList.Any(selection => selection.ScanningForFiles) && totalWaitMs < 10 * 1000) //wait for scanning to finish, max 10 seconds
                {
                    Thread.Sleep(10);
                    totalWaitMs += 10;
                }

                using (_lock.ReadLock())
                    return _store.SelectMany(sp => sp.FilesInGalleryOrder ?? sp.Files).ToList().AsEnumerable();
            }
        }

        /// <summary>
        /// Checks if selected path (file/folder) already exists
        /// </summary>
        /// <param name="path"></param>
        public bool IsPathAdded(string path)
        {
            using (_lock.WriteLock())
            {
                return _store.Any(sp => sp.Path.TrimEnd('\\').Equals(path.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase));
            }
        }

        /// <summary>
        /// Gets count of selected path
        /// </summary>
        public int SelectedPathCount
        {
            get
            {
                using (_lock.WriteLock())
                    return _store.Count;
            }
        }

        public string GetFirstPath()
        {
            using (_lock.WriteLock())
            {
                var selectedPath = _store.FirstOrDefault();
                if (selectedPath == null) return null;
                else return selectedPath.Path;
            }
        }

        /// <summary>
        /// Adds a new path to the store. This method returns the result just after making entry in selected path but all files to process will populate only after 
        /// </summary>
        /// <param name="path">The file or directory path.</param>
        /// <param name="scanSubDirectories">Indicates whether subdirectories should be scanned.</param>
        /// <returns>The result of the add operation.</returns>
        public PathAddedResult Enqueue(string path, bool scanSubDirectories = false)
        {
            using (_lock.WriteLock())
            {
                try
                {
                    path = Path.GetFullPath(path);
                    if (_store.Any(sp => sp.Path.TrimEnd('\\').Equals(path.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)))
                        return PathAddedResult.AlreadyExists;

                    var selectedPath = new SelectedPath(path, scanSubDirectories);
                    selectedPath.ScanFinished += (_, _) => RemoveEditsOfUnselectedFiles();
                    _store.Add(selectedPath);
                    UIThreadHelper.RunOnUIThread(() =>
                    {
                        lock (_uiStoreLock)
                        {
                            if (_store.Count != _uiStore.Count) //UI thread was not running earlier, now recreate ui_Store
                            {
                                _uiStore.Clear();
                                foreach(var sp in _store)
                                    _uiStore.Add(sp);
                            }
                            else if (!_uiStore.Contains(selectedPath)) 
                                _uiStore.Add(selectedPath);
                        }
                        OnPropertyChanged(nameof(SelectedPaths));
                    });

                    return PathAddedResult.Success;
                }
                catch (ArgumentException)
                {
                    return PathAddedResult.InvalidPath;
                }
            }
        }

        /// <summary>
        /// Removes a specified path from the store in a thread-safe manner.
        /// </summary>
        /// <param name="path">The path to remove.</param>
        /// <returns>True if the path was removed, false if it was not found.</returns>
        public bool Remove(string path)
        {
            using (_lock.WriteLock())
            {
                var selectedPath = _store.FirstOrDefault(sp => sp.Path.Equals(path, StringComparison.OrdinalIgnoreCase));

                if (selectedPath == null) return false;
                
                _store.Remove(selectedPath);
                UIThreadHelper.RunOnUIThread(() =>
                {
                    lock (_uiStoreLock)
                        _uiStore.Remove(selectedPath);
                    OnPropertyChanged(nameof(SelectedPaths));
                });
                selectedPath.CancelScanning();
                selectedPath.Cleanup();
                RemoveEditsOfUnselectedFiles();
                //OnPropertyChanged(nameof(SelectedPaths));
                return true;
            }
        }

        /// <summary>
        /// Change setting of scanning the added path to include Subdirectories or not. No change if settings are not changed. 
        /// </summary>
        /// <param name="path">The path to remove.</param>
        /// <param name="includeSubDirectories">Should Include Sub-Directories or not</param>
        /// <returns>True if the path was found as selected path and will be taken up for making setting change if aplicable.</returns>
        public bool ChangeIncludeSubDirectoriesSetting(string path, bool includeSubDirectories)
        {
            using (_lock.ReadLock())
            {
                var selectedPath = _store.FirstOrDefault(sp => sp.Path.Equals(path, StringComparison.OrdinalIgnoreCase));

                if (selectedPath == null) return false;

                selectedPath.ChangeToIncludeSubDirectories(includeSubDirectories);

                return true;
            }
        }

        /// <summary>
        /// Remove all stored paths in a thread-safe manner.
        /// </summary>
        public void RemoveAll()
        {
            using (_lock.WriteLock())
            {
                _store.ForEach(selectedPath => selectedPath.CancelScanning());
                _store.ForEach(selectedPath => selectedPath.Cleanup());
                _store.Clear();
                RemoveEditsOfUnselectedFiles();
                UIThreadHelper.RunOnUIThread(() =>
                {
                    lock (_uiStoreLock)
                        _uiStore.Clear();
                    OnPropertyChanged(nameof(SelectedPaths));
                });
                OnPropertyChanged(nameof(SelectedPaths));
            }
        }

        /// <summary>
        /// Removes edits of files that are no longer selected. Waits until every file list is complete, as a rescan empties it before filling it again, and each scan calls this when it ends.
        /// </summary>
        private void RemoveEditsOfUnselectedFiles()
        {
            if (ImageEditStore.IsEmpty)
                return;

            using (_lock.ReadLock())
            {
                if (_store.All(selectedPath => selectedPath.FilesInGalleryOrder != null))
                    ImageEditStore.RetainOnly(_store.SelectMany(selectedPath => selectedPath.Files).Select(file => file.FilePath));
            }
        }

        public async Task GeneratePreCompressionWarnings(OutputSettings settings, bool multipleSelectedPath)
        {
            WarningHelper.Instance.ClearPreCompressionWarning();

            var filesToCompress = GetAllFiles.Where(file => !file.ExcludeAndHide && !file.ExcludeAndShow).ToList();

            foreach (var file in filesToCompress)
            {
                var outputPath = file.GetOutputPath(settings, multipleSelectedPath, false);
                if (settings.OutputLocationSettings != OutputLocationSetting.ReplaceOriginal)
                {
                    if (file.IsReplaceOperation)
                    {
                        WarningHelper.Instance.AddPreWarning(PreCompressionWarningType.LoosingOriginalImage, file);
                        continue; //don't want to put more warning for same file.
                    }
                }

                if (!settings.SkipIfFileExists && File.Exists(outputPath))
                {
                    WarningHelper.Instance.AddPreWarning(PreCompressionWarningType.FileAlreadyExists, file);
                    continue; //don't want to put more warning for same file.
                }

                if (settings.Format == OutputFormat.KeepSame)
                {
                    if (!string.Equals(Path.GetExtension(file.FilePath), Path.GetExtension(outputPath), StringComparison.InvariantCultureIgnoreCase))
                    {
                        WarningHelper.Instance.AddPreWarning(PreCompressionWarningType.FileFormatChanged, file);
                    }
                }
            }
        }
    }
}