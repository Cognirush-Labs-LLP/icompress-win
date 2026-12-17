using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml;

namespace miCompressor.core;

public class MetadataCopyHelper
{
    private readonly ProcessExecutor _executor;

    public MetadataCopyHelper()
    {
        // Not exiftool.exe: it can't find its own files if the app's path has characters outside the PC's code page, such as in the Windows user's name.
        _executor = new ProcessExecutor(@"exiftool\exiftool_files\perl.exe");
    }

    /// <summary>
    /// Removes unsafe metadata (thumbnail images) from current image and copies from supplied image path. 
    /// </summary>
    /// <param name="copyFromImagePath"></param>
    /// <param name="copyToImagePath"></param>
    /// <param name="resized">False if the image is excluded from batch resize, so the print DPI of the resize setting doesn't apply to it.</param>
    /// <returns></returns>
    /// <exception cref="FileNotFoundException">Both file should exist.</exception>
    public int Copy(string copyFromImagePath, string copyToImagePath, OutputSettings settings, bool resized)
    {
        // Magick.NET writes a bare JXL codestream. ExifTool needs permission to
        // wrap it in an ISO BMFF container before EXIF/XMP can be written.
        string[] formatOptions = OutputFormatHelper.GetOutputFormatFor(copyToImagePath) == OutputFormat.Jxl ? ["-m"] : [];
        int exitCode;

        if (settings.CopyMetadata)
        {
            if (string.IsNullOrWhiteSpace(copyFromImagePath) || !File.Exists(copyFromImagePath))
                throw new FileNotFoundException("Image file to copy metadata from, not found", copyFromImagePath);
            if (string.IsNullOrWhiteSpace(copyToImagePath) || !File.Exists(copyToImagePath))
                throw new FileNotFoundException("Image file to copy metadata to, not found", copyToImagePath);

            Run([.. formatOptions, "-exif:all=", "-tagsfromfile", "@", "-exif:all", "-thumbnailimage", "-unsafe", "-overwrite_original", copyToImagePath]); //required mainly for WebP image, when created from RAW

            List<string> options = ["-EXIF:all"];
            if (settings.CopyIPTC && !settings.SkipSensitiveMetadata)
                options.AddRange(["-IPTC:all", "-IPTC:CodedCharacterSet"]); // IPTC:all leaves out the character set, without which other languages turn into "????"
            if (settings.CopyXMP && !settings.SkipSensitiveMetadata)
                options.Add("-XMP:all");

            // ICC profile is not copied: the compressor already wrote the one matching output pixels (which may be converted to sRGB).
            options.AddRange(["-ThumbnailImage=", "-Software=Mass Image Compressor", "-trailer:all=", "-unsafe"]);

            if (settings.SkipSensitiveMetadata)
            {
                options.AddRange(["-GPS*=", "-*Serial*=", "-PersonInImage=", "-Time:all=", "-comment=", "-*Comment="]);
            }

            bool forPrint = resized && (settings.DimensionStrategy == DimensionReductionStrategy.FitInFrame || settings.DimensionStrategy == DimensionReductionStrategy.FixedWidth);
            string dpi = forPrint ? "300" : "72";
            if (OutputFormatHelper.GetOutputFormatFor(copyToImagePath) == OutputFormat.Jpg)
                options.AddRange(["-EXIF:ResolutionUnit=inches", $"-EXIF:XResolution={dpi}", $"-EXIF:YResolution={dpi}", $"-JFIF:XResolution={dpi}", $"-JFIF:YResolution={dpi}", "-JFIF:ResolutionUnit=inches"]);
            else
                options.Add($"-dpi={dpi}");

            exitCode = Run([.. formatOptions, "-tagsFromFile", copyFromImagePath, .. options, "-Orientation#=0", "-overwrite_original", copyToImagePath]);
        }
        else
        {
            // Color information isn't metadata: removing it changes how colors render.
            exitCode = Run([.. formatOptions, "-all:all=", "-tagsFromFile", "@", "-ICC_Profile", "-PNG:Gamma", "-PNG:SRGBRendering", "-overwrite_original", copyToImagePath]);
        }

        if (settings.RetainDateTime)
        {
            try
            {
                File.SetCreationTimeUtc(copyToImagePath, File.GetCreationTimeUtc(copyFromImagePath));
                File.SetLastWriteTimeUtc(copyToImagePath, File.GetLastWriteTimeUtc(copyFromImagePath));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // The image itself is fine, so it isn't reported as failed.
                MicLog.Warning($"Could not keep created/modified time for {copyToImagePath}: {ex.Message}");
            }
        }

        return exitCode;
    }

    /// <summary>
    /// Runs ExifTool with the given arguments, one per line on its standard input. On the command line it would lose names in languages other than the PC's own.
    /// </summary>
    private int Run(IEnumerable<string> arguments) =>
        _executor.Execute("exiftool.pl -charset filename=utf8 -@ -", workingDirectory: Path.GetDirectoryName(_executor.ExePath), input: string.Join("\n", arguments) + "\n");
}
