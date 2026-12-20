using ImageMagick;
using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using Windows.Storage;
using Windows.Storage.FileProperties;

namespace miCompressor.core
{
    /// <summary>
    /// Represents an image file, storing metadata and relative path for compression.
    /// Uses async loading to prevent UI blocking and supports automatic UI updates.
    /// </summary>
    [WinRT.GeneratedBindableCustomProperty] // ImageThumbnailView binds to Thumbnail in code, where the XAML compiler can't check it
    public partial class MediaFileInfo : INotifyPropertyChanged
    {
        /// <summary>
        /// The root directory selected by the user.
        /// </summary>
        public string SelectedRootPath { get; }

        /// <summary>
        /// The full path to the image file.
        /// </summary>
        public FileInfo FileToCompress { get; }

        /// <summary>
        /// The full path to the image file.
        /// </summary>
        public string FilePath => FileToCompress.FullName;

        /// <summary>
        /// Used only for logging purpose.
        /// </summary>
        public string ShortName;

        /// <summary>
        /// <see cref="ShortName"/>, shortened if it's too long for the row it's shown on.
        /// </summary>
        public string ShortNameToShow => HumanReadable.MiddleEllipsis(ShortName);


        /// <summary>
        /// The relative path of the image within the selected directory.
        /// </summary>
        public string RelativePath => Path.GetRelativePath(SelectedRootPath, FileToCompress.FullName);

        /// <summary>
        /// The relative path of directory containing the image within the selected directory.
        /// </summary>
        public string RelativeImageDirPath => Path.GetDirectoryName(RelativePath) ?? string.Empty;

        private uint width;

        /// <summary>
        /// The width of the input image in pixels.
        /// </summary>
        public uint Width
        {
            get => width;
            private set
            {
                width = value;
                OnPropertyChanged(nameof(Width));
                OnPropertyChanged(nameof(DimensionsToShow));
            }
        }


        private uint height;
        /// <summary>
        /// The height of the input image in pixels.
        /// </summary>
        public uint Height
        {
            get => height;
            private set
            {
                height = value;
                OnPropertyChanged(nameof(Height));
                OnPropertyChanged(nameof(DimensionsToShow));
            }
        }

        private ulong _fileSize;
        /// <summary>
        /// The size of the input image file in bytes.
        /// </summary>
        public ulong FileSize
        {
            get => _fileSize;
            private set
            {
                _fileSize = value;
                OnPropertyChanged(nameof(FileSize));
                OnPropertyChanged(nameof(FileSizeToShow));
            }
        }

        public string FileSizeToShow => HumanReadable.FileSize(fileSize: FileSize);

        private ulong _compressedFileSize;
        /// <summary>
        /// The size of the input image file in bytes.
        /// </summary>
        public ulong CompressedFileSize
        {
            get => _compressedFileSize;
            private set
            {
                _compressedFileSize = value;
                OnPropertyChanged(nameof(CompressedFileSize));
                OnPropertyChanged(nameof(CompressedFileSizeToShow));
                OnPropertyChanged(nameof(CompressedFileSizeReduction));
            }
        }

        private string lastCompressedFileExt = "";
        [AutoNotify] public partial string LastCompressedFileExt { get; set; }

        public string CompressedFileSizeToShow => CompressedFileSize == 0 ? " - " : HumanReadable.FileSize(fileSize: CompressedFileSize);
        public string CompressedFileSizeReduction {
            get
            {
                if (FileSize == 0)
                    return " -- ";
                if (CompressedFileSize == 0)
                    return Texts.PreviewClickCompressed;
                
                var reducedPercentage = 100.0 - (100.0 * (double)CompressedFileSize / (double)FileSize);

                string upOrdown;
                if (reducedPercentage == 0)
                    upOrdown = "↓ 😐";
                else if (reducedPercentage > 0)
                    upOrdown = "↓ 🙂";
                else
                    upOrdown = "↑ 😢";
                return reducedPercentage.ToString("0.##") + $"% {upOrdown}";
            }
        }

        private string compressedFileDimensionToShow = "";
        [AutoNotify] public partial string CompressedFileDimensionToShow { get; set; }
        private uint compressedWidth = 0;
        [AutoNotify] public partial uint CompressedWidth { get; set; }
        private uint compressedHeight = 0;
        [AutoNotify] public partial uint CompressedHeight { get; set; }


        private string? cameraModel;
        [AutoNotify] public partial string? CameraModel { get; set; }

        private DateTimeOffset? dateTaken;
        [AutoNotify] public partial DateTimeOffset? DateTaken { get; set; }


        /// <summary>
        /// Exclude the media from processing and hide the file in gallery, used for files are not eligible due to filter settings.
        /// </summary>
        private bool excludeAndHide = false;
        [AutoNotify] public partial bool ExcludeAndHide { get; set; }

        /// <summary>
        /// Exclude the media from processing but do not hide the file in gallery, may be show it grayed out
        /// </summary>
        private bool excludeAndShow = false;
        [AutoNotify] public partial bool ExcludeAndShow { get; set; }

        public bool IsMetadataLoaded => Width != 0 && Height != 0 && FileSize != 0;

        /// <summary>
        /// Rotation and crop chosen by the user, null if the image is not edited. Shared by all objects of the same file.
        /// </summary>
        public ImageEdit? Edit
        {
            get => ImageEditStore.Get(FilePath);
            set => ImageEditStore.Set(FilePath, value);
        }

        /// <summary>
        /// True if the user chose this image's size themselves, which excludes it from batch resize.
        /// </summary>
        public bool OverridesBatchResize => Edit?.OverridesBatchResize == true;

        public bool IsEdited => Edit != null;

        /// <summary>
        /// Called by <see cref="FileStore"/> when the file's edit changes, as that can happen through another object of the same file.
        /// </summary>
        internal void NotifyEditChanged()
        {
            OnPropertyChanged(nameof(Edit));
            OnPropertyChanged(nameof(OverridesBatchResize));
            OnPropertyChanged(nameof(IsEdited));
        }

        /// <summary>
        /// Determines whether this operation is replacing the original file.
        /// Used when OutputLocationSetting is set to ReplaceOriginal.
        /// </summary>
        public bool IsReplaceOperation { get; private set; } = false;

        /// <summary>
        /// returns excludeAndHide AND excludeAndShow
        /// </summary>
        public bool ShouldProcess
        {
            get { return excludeAndHide && excludeAndShow; }
        }

        public string DimensionsToShow
        {
            get
            {
                return $"{width} x {height}";
            }
        }

        /// <summary>
        /// Initializes a new instance of <see cref="MediaFileInfo"/>.
        /// </summary>
        /// <param name="selectedPath">The root directory selected by the user.</param>
        /// <param name="mediaFile">FileInfo of the image/video</param>
        /// <exception cref="FileNotFoundException">Throws exception if file doesn't exist.</exception>
        public MediaFileInfo(string selectedPath, FileInfo mediaFile)
        {
            if (!mediaFile.Exists)
                throw new FileNotFoundException("File not found", mediaFile.FullName);
            
            SelectedRootPath = selectedPath;
            FileToCompress = mediaFile;
            ShortName = mediaFile.Name;
            FileSize = (ulong)mediaFile.Length;

            // Load metadata asynchronously
            //UIThreadHelper.RunOnUIThreadAsync(async () => LoadImageMetadataAsync());
            _ = LoadImageMetadataAsync();
        }

        /// <summary>
        /// Loads image metadata asynchronously without blocking the UI.
        /// </summary>
        private async Task LoadImageMetadataAsync(bool force = false)
        {
            if (!force && IsMetadataLoaded)
                return;

            if (false && //IMP: REMOVED OPTION OF LOADING USING StorageFile due to performance issue
                !CodeConsts.SupportedCameraExtensionsWithDot.Contains(Path.GetExtension(FileToCompress.FullName).ToLowerInvariant()))
            {
                ImageMetadata? outputMeta = await LoadImageMetadataAsync(FileToCompress.FullName, loadFileSize: false);
                Width = outputMeta?.Width ?? 0;
                Height = outputMeta?.Height ?? 0;
            }
            if( Height == 0 || Width == 0 )
            {
                try
                {
                    MagickImageInfo imageInfo = new MagickImageInfo(FileToCompress.FullName);
                    switch (imageInfo.Orientation)
                    {
                        case Orientation.LeftTop:  // Rotated 90° CW, horizontal flip
                        case Orientation.RightTop:  // Rotated 90° CW
                        case Orientation.RightBottom:  // Rotated 90° CCW, horizontal flip
                        case Orientation.LeftBottom:  // Rotated 90° CCW, 
                            Width = imageInfo.Height;
                            Height = imageInfo.Width;
                            break;
                        default:
                            Width = imageInfo.Width;
                            Height = imageInfo.Height;
                            break;
                    }
                }
                catch
                {
                    //TODO: This image will fail to compress, inform user in advance.
                }
            }

            OnPropertyChanged(nameof(DimensionsToShow));
            //CameraModel = outputMeta?.CameraModel;
            //DateTaken = outputMeta?.DateTaken;
        }

        /// <summary>
        /// Loads image metadata asynchronously without blocking the UI.
        /// If no file path is provided, it loads metadata for the original file.
        /// </summary>
        /// <param name="filePath">The full path of the file to load metadata from.</param>
        /// <param name="loadFileSize">True if file size is required. This is to save time</param>
        /// <returns>Returns an ImageMetadata object containing the extracted details.</returns>
        private async Task<ImageMetadata?> LoadImageMetadataAsync(string filePath, bool loadFileSize = true)
        {
            //Debug.WriteLineIf(debugThisClass, $"Loading file metadata {Path.GetFileName(filePath)}");
            try
            {
                StorageFile file = await StorageFile.GetFileFromPathAsync(filePath);
                ImageProperties properties = await file.Properties.GetImagePropertiesAsync();

                if (properties.Width > 0 && properties.Height > 0)
                {
                    return new ImageMetadata
                    {
                        Width = properties.Width,
                        Height = properties.Height,
                        FileSize = loadFileSize ? (ulong)new FileInfo(filePath).Length : 0,
                        //CameraModel = properties.CameraModel,
                        //DateTaken = properties.DateTaken
                    };
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading metadata for {filePath}: {ex.Message}");
            }

            // Windows does not provide image properties for every format (notably
            // JPEG XL). Magick.NET is already the application's decoding fallback,
            // so use it to validate the output and obtain its dimensions.
            try
            {
                MagickImageInfo imageInfo = new MagickImageInfo(filePath);
                uint imageWidth = imageInfo.Width;
                uint imageHeight = imageInfo.Height;

                switch (imageInfo.Orientation)
                {
                    case Orientation.LeftTop:
                    case Orientation.RightTop:
                    case Orientation.RightBottom:
                    case Orientation.LeftBottom:
                        (imageWidth, imageHeight) = (imageHeight, imageWidth);
                        break;
                }

                if (imageWidth == 0 || imageHeight == 0)
                    return null;

                return new ImageMetadata
                {
                    Width = imageWidth,
                    Height = imageHeight,
                    FileSize = loadFileSize ? (ulong)new FileInfo(filePath).Length : 0
                };
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Magick.NET could not load metadata for {filePath}: {ex.Message}");
                return null;
            }
        }


        /// <summary>
        /// Generates the output path based on the specified output settings.
        /// Determines the appropriate file path based on multiple settings such as
        /// location strategy, file naming modifications, and preview mode.
        /// There is no guarantee that the actual file creation path will be same as this method returns temporary path for replace operations. 
        /// Throws <see cref="InvalidOperationException"/> if required settings are missing.
        /// Throws <see cref="NotSupportedException"/> if an unsupported OutputLocationSetting is encountered.
        /// </summary>
        /// <param name="outputSettings">The output settings.</param>
        /// <param name="onlyPreview">If true, the output will be stored in a temporary directory.</param>
        /// <returns>The full path of the output file. Doesn't actually create file or directory.</returns>
        /// <remarks>
        /// The following variables in <paramref name="outputSettings"/> must be properly set before calling this method:
        /// <list type="bullet">
        /// <item><description><c>outputFolder</c> (required for UserSpecificFolder strategy)</description></item>
        /// <item><description><c>prefix</c></description></item>
        /// <item><description><c>suffix</c></description></item>
        /// <item><description><c>replaceFrom</c> (optional but affects filename transformation)</description></item>
        /// <item><description><c>replaceTo</c> (optional, used with replaceFrom)</description></item>
        /// </list>
        /// <para>This method may throw an exception if required output settings are not provided.</para>
        /// </remarks>
        public string GetOutputPath(OutputSettings outputSettings, bool multipleFolderSelected, bool onlyPreview)
        {
            IsReplaceOperation = false;
            string outputDirectory;
            string originalFileName = Path.GetFileNameWithoutExtension(FileToCompress.Name);
            string fileExtension = outputSettings.Format.GetOutputExtension(FileToCompress.Name);

            // Apply ReplaceFrom/ReplaceTo if specified
            if (!string.IsNullOrEmpty(outputSettings.ReplaceFrom))
            {
                originalFileName = originalFileName.Replace(outputSettings.ReplaceFrom, outputSettings.ReplaceTo);
            }

            // Apply prefix and suffix
            string modifiedFileName = $"{outputSettings.Prefix}{originalFileName}{outputSettings.Suffix}{fileExtension}";

            if (onlyPreview || outputSettings.OutputLocationSettings == OutputLocationSetting.ReplaceOriginal)
            {
                // Store in temp directory
                outputDirectory = TempDataManager.GetTempStorageDirPath(RelativeImageDirPath);
                IsReplaceOperation = outputSettings.OutputLocationSettings == OutputLocationSetting.ReplaceOriginal;
            }
            else
            {
                switch (outputSettings.OutputLocationSettings)
                {
                    case OutputLocationSetting.InCompressedFolder:
                        outputDirectory = FileToCompress.Directory!.FullName;
                        if (Directory.Exists(SelectedRootPath))
                        {
                            outputDirectory = Path.Combine(SelectedRootPath, CodeConsts.compressedDirName, RelativeImageDirPath);
                        }
                        else
                        {
                            outputDirectory = Path.Combine(FileToCompress.Directory!.FullName, CodeConsts.compressedDirName);
                        }
                        break;

                    case OutputLocationSetting.SameFolderWithFileNameSuffix:
                        outputDirectory = FileToCompress.Directory!.FullName;
                        break;

                    case OutputLocationSetting.UserSpecificFolder:
                        if (!string.IsNullOrWhiteSpace(outputSettings.OutputFolder))
                        {
                            if (multipleFolderSelected && Directory.Exists(SelectedRootPath))
                            {
                                outputDirectory = Path.Combine(outputSettings.OutputFolder, new DirectoryInfo(SelectedRootPath).Name, RelativeImageDirPath);
                            }
                            else
                                outputDirectory = Path.Combine(outputSettings.OutputFolder, RelativeImageDirPath);
                        }
                        else
                        {
                            throw new InvalidOperationException("User specified output folder is not set.");
                        }
                        break;

                    default:
                        throw new NotSupportedException("Unsupported OutputLocationSetting");
                }
            }

            var outputPath = Path.Combine(outputDirectory, modifiedFileName);

            // If the output path is the same as the original file, store in temp directory. This can happen when user selects the same folder for output but not ReplaceOriginal option.
            if (FileToCompress.FullName.Equals(outputPath, StringComparison.OrdinalIgnoreCase))
            {
                outputDirectory = TempDataManager.GetTempStorageDirPath(RelativeImageDirPath);
                IsReplaceOperation = true;
            }

            if (onlyPreview)
            {
                IsReplaceOperation = false;
                modifiedFileName = Path.GetTempFileName() + Path.GetExtension(modifiedFileName);
            }

            return Path.Combine(outputDirectory, modifiedFileName);
        }

        /// <summary>
        /// Finalizes the output operation by verifying file size before replacing or saving.
        /// Ensures that the original file is not replaced or duplicated with a larger one.
        /// If compression fails, it copies the original file when appropriate.
        /// </summary>
        /// <param name="outputPath">The path where the compressed file was saved.</param>
        /// <param name="outputSettings">The output settings to get height and width of output image.</param>
        /// <returns>
        /// A tuple with:
        /// 1. wasOriginalFileUsed (True if we discarded the compressed file and kept the original).
        /// 2. failedToFreezeOutput (True if the compressed file was corrupt or unreadable).
        /// </returns>
        public async Task<(bool wasOriginalFileUsed, bool failedToFreezeOutput)> FreezeOutputAsync(
            string outputPath, OutputSettings outputSettings)
        {
            (uint expectedWidth, uint expectedHeight) = DimensionHelper.GetOutputDimensions(outputSettings, width, height);

            FileInfo outputFile = new FileInfo(outputPath);
            
            try
            {
                outputFile.Refresh();
                CompressedFileSize = (ulong)outputFile.Length;
                LastCompressedFileExt = Path.GetExtension(outputPath).Replace(".","").ToUpperInvariant();
            }
            catch
            {
                return (false, true); // no file was created.
            }

            if (!outputFile.Exists)
            {
                // Compression failed, decide whether to copy original
                if (ShouldCopyOriginal(expectedWidth, expectedHeight, outputPath))
                {
                    CopyFile(FileToCompress.FullName, outputPath, overwrite: true);
                    CompressedFileSize = FileSize;
                    return (true, false); // Original file used, output file missing but not corrupt
                }
                return (false, true); // Output file missing/corrupt and can't be replaced
            }

            // Load metadata for the compressed file
            ImageMetadata? outputMeta = await LoadImageMetadataAsync(outputPath, loadFileSize: false);
            if (outputMeta != null)
            {
                outputMeta.FileSize = (uint)outputFile.Length;
                CompressedWidth = outputMeta.Width;
                CompressedHeight = outputMeta.Height;
                CompressedFileDimensionToShow = $"{outputMeta.Width} x {outputMeta.Height}";
            }



            if (outputMeta == null)
            {
                CompressedFileDimensionToShow = Texts.PreviewCompressionFailed;

                // The output file might be corrupt
                if (ShouldCopyOriginal(expectedWidth, expectedHeight, outputPath))
                {
                    CopyFile(FileToCompress.FullName, outputPath, overwrite: true);
                    CompressedFileSize = FileSize;
                    return (true, false); // Used original file, output file unreadable but not fatal
                }

                if (IsReplaceOperation)
                {
                    outputFile.Delete();
                    return (true, true); // Used original file, and failed to freeze output
                }

                return (false, true); // Output file exists but is unreadable, freezing failed
            }

            if (IsLargerFileWithoutChange(outputMeta, outputPath))
            {
                if (IsReplaceOperation)
                {
                    RemoveReadonly(outputFile.FullName);
                    outputFile.Delete();
                    return (true, false); // Original file used, output file discarded
                }

                CopyFile(FileToCompress.FullName, outputPath, overwrite: true);

                CompressedFileSize = FileSize;
                return (true, false); // Original file used instead of larger compressed file
            }

            // A replace operation moves the compressed file over the original. If the format had to change, as the app can't write
            // the original's (photo.tif saved as JPEG), it goes beside the original as photo.jpg instead, and the original stays.
            if (IsReplaceOperation)
            {
                RemoveReadonly(outputFile.FullName);

                if (HasSameExtension(outputPath))
                {
                    RemoveReadonly(FileToCompress.FullName);
                    File.Move(outputFile.FullName, FileToCompress.FullName, overwrite: true);

                    // The source now has the edit in it. Keeping the edit would apply it again on the next run.
                    if (Edit != null)
                    {
                        Edit = null;
                        Width = outputMeta.Width;
                        Height = outputMeta.Height;
                    }
                }
                else
                {
                    string besideOriginal = Path.ChangeExtension(FileToCompress.FullName, outputFile.Extension);
                    // Never overwrite another file: photo.jpg may be the user's own, or the output of photo.heic in the same batch.
                    if (File.Exists(besideOriginal))
                    {
                        outputFile.Delete();
                        throw new ReplaceTargetExistsException(besideOriginal);
                    }
                    File.Move(outputFile.FullName, besideOriginal);
                }
            }

            // An icon holds many sizes of the image, so being larger than a small input is expected.
            if (outputMeta.FileSize > FileSize && OutputFormatHelper.GetOutputFormatFor(outputPath) != OutputFormat.Ico)
                WarningHelper.Instance.AddPostWarning(PostCompressionWarningType.FileSizeIncreased, this);

            return (false, false); // Compressed file used successfully
        }

        /// <summary>
        /// Determines if the original file should be copied instead of the output file.
        /// </summary>
        /// <param name="expectedWidth">Expected width of the output image.</param>
        /// <param name="expectedHeight">Expected height of the output image.</param>
        /// <param name="outputPath">Path of the compressed file.</param>
        /// <returns>True if the original file should be copied instead.</returns>
        private bool ShouldCopyOriginal(uint expectedWidth, uint expectedHeight, string outputPath)
        {
            return Edit == null && HasSameExtension(outputPath) && HasSameDimensions(expectedWidth, expectedHeight);
        }

        /// <summary>
        /// Checks if the given output file is larger while having the same dimensions and extension.
        /// </summary>
        /// <param name="outputMeta">Metadata of the compressed file.</param>
        /// <param name="outputFilePath">Path of the compressed file.</param>
        /// <returns>True if the output file is larger without any useful change.</returns>
        private bool IsLargerFileWithoutChange(ImageMetadata outputMeta, string outputFilePath)
        {
            return Edit == null && outputMeta.FileSize >= FileSize && HasSameDimensions(outputMeta.Width, outputMeta.Height) && HasSameExtension(outputFilePath);
        }

        /// <summary>
        /// Checks if the given file has the same extension as the original file.
        /// </summary>
        /// <param name="filePath">Path of the file to compare.</param>
        /// <returns>True if the file extension matches the original.</returns>
        private bool HasSameExtension(string filePath)
        {
            return string.Equals(Path.GetExtension(FileToCompress.FullName), Path.GetExtension(filePath), StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Checks if the given dimensions match the original file dimensions.
        /// </summary>
        /// <param name="width">Width of the file to compare.</param>
        /// <param name="height">Height of the file to compare.</param>
        /// <returns>True if the dimensions match the original.</returns>
        private bool HasSameDimensions(uint width, uint height)
        {
            return Width == width && Height == height;
        }

        private void CopyFile(string from, string to, bool overwrite = true)
        {
            RemoveReadonly(to);
            File.Copy(from, to, overwrite: true);
        }

        private bool RemoveReadonly(string destFile)
        {
            if (File.Exists(destFile))
            {
                FileInfo fi = new FileInfo(destFile);
                // Remove the read-only attribute if it exists
                if (fi.IsReadOnly)
                {
                    fi.IsReadOnly = false;
                    return true;
                }
            }
            return false;
        }


        /// <summary>
        /// Represents metadata extracted from an image file.
        /// </summary>
        private class ImageMetadata
        {
            public uint Width { get; set; }
            public uint Height { get; set; }
            public ulong FileSize { get; set; }
            public string? CameraModel { get; set; }
            public DateTimeOffset? DateTaken { get; set; }
        }


    }

    /// <summary>
    /// Replace Original had to save a file in another format, and a file already has the original's name with the new extension.
    /// </summary>
    public sealed class ReplaceTargetExistsException(string path) : IOException($"'{path}' already exists.");
}
