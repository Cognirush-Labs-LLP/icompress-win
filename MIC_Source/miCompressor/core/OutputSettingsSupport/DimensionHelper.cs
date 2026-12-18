using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace miCompressor.core
{
    /// <summary>
    /// Represents a standard print dimension with a common name, long edge, short edge, and optional margin.
    /// Provides methods to retrieve common print dimensions and lookup names based on dimensions.
    /// </summary>
    [WinRT.GeneratedBindableCustomProperty] // ComboBox DisplayMemberPath in DimensionSettingsView
    public partial class PrintDimension : INotifyPropertyChanged
    {
        /// <summary>
        /// The friendly name of the print size (e.g., "4R - Postcard Size"). This is never used in OutputSettings. Only user facing for combobox option string.
        /// </summary>
        private string commonName;
        [AutoNotify] public partial string CommonName { get; set; }

        /// <summary>
        /// The long edge of the print in inches.   
        /// Reduce margin from this to get the actual image size and multiply by 300 to get the pixel value as 300 DPI is considered for FitInFrame and FixedInFrame.
        /// </summary>
        private double longEdgeInInch;
        [AutoNotify] public partial double LongEdgeInInch { get; set; }

        /// <summary>
        /// The short edge of the print in inches. Like long edge, reduce margin from this to get the actual image size and multiply by 300 to get the pixel value as 300 DPI is considered for FitInFrame and FixedInFrame.
        /// </summary>
        private double shortEdgeInInch;
        [AutoNotify] public partial double ShortEdgeInInch { get; set; }

        /// <summary>
        /// Margin in inch to be left in the image when fitting/fixing in a frame. This is used when dimension strategy is set to FitInFrame and FixedInFrame.
        /// The margin is in inch and is applied to all four sides of the image. 
        /// Multiply by 300 to get the pixel value as 300 DPI is considered for FitInFrame and FixedInFrame.
        /// </summary>
        private double margin;
        [AutoNotify] public partial double Margin { get; set; }


        /// <summary>
        /// Initializes a new instance of the <see cref="PrintDimension"/> class with a specified common name.
        /// </summary>
        /// <param name="commonName">The friendly name of the print size.</param>
        /// <param name="longEdge">The longer edge of the print in inches.</param>
        /// <param name="shortEdge">The shorter edge of the print in inches.</param>
        /// <param name="margin">Optional margin size in inches (default is 0.25").</param>
        public PrintDimension(string commonName, double longEdge, double shortEdge, double margin = 0.25)
        {
            this.commonName = commonName;
            this.longEdgeInInch = longEdge;
            this.shortEdgeInInch = shortEdge;
            this.margin = margin;
        }

        /// <summary>
        /// Only for Deserialization purpose. 
        /// </summary>
        public PrintDimension() : this(Texts.PrintWallet, 3.5, 2.5, 0.08)
        {           
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="PrintDimension"/> class without specifying a name.
        /// The common name is automatically determined based on dimensions.
        /// </summary>
        /// <param name="longEdge">The longer edge of the print in inches.</param>
        /// <param name="shortEdge">The shorter edge of the print in inches.</param>
        /// <param name="margin">Optional margin size in inches (default is 0.25").</param>
        public PrintDimension(double longEdge, double shortEdge, double margin = 0.25)
        {
            this.longEdgeInInch = longEdge;
            this.shortEdgeInInch = shortEdge;
            this.margin = margin;
            this.commonName = GetNameFromDimensions(longEdge, shortEdge);
        }

        /// <summary>
        /// Sets values such that no property changed call back is invoked for each property. Helpful when dealing with combobox + textbox for allowing custom values. property change even for ALL properties are invoked once all properties are set.
        /// </summary>
        /// <param name="printDimension">PrintDimension to copy value from </param>
        public void CopyValues(PrintDimension printDimension)
        {
            bool longEdgeInInchChanged = false;
            bool shortEdgeInInchChanged = false;
            bool marginChanged = false;

            if (this.longEdgeInInch != printDimension.longEdgeInInch)
            {
                this.longEdgeInInch = printDimension.longEdgeInInch;
                longEdgeInInchChanged = true;
            }
            if (this.shortEdgeInInch != printDimension.shortEdgeInInch)
            {
                this.shortEdgeInInch = printDimension.shortEdgeInInch;
                shortEdgeInInchChanged = true;
            }
            if (this.margin != printDimension.margin)
            {
                this.margin = printDimension.margin;
                marginChanged = true;
            }

            if (longEdgeInInchChanged)
            {
                OnPropertyChanged(nameof(LongEdgeInInch));
            }
            if (shortEdgeInInchChanged)
            {
                OnPropertyChanged(nameof(ShortEdgeInInch));
            }
            if (marginChanged)
            {
                OnPropertyChanged(nameof(Margin));
            }
        }
        /// <summary>
        /// Retrieves a list of common print dimensions with their respective sizes and margins.
        /// </summary>
        /// <returns></returns>
        public static PrintDimension[] GetCommonPrintDimensions() =>
        [

            new(Texts.PrintCustom,0,0,0),
            
            // Small Prints
            new(Texts.PrintWallet, 3.5, 2.5, 0.08),
            new(Texts.Print3R, 5, 3.5, 0.08),

            // Standard Prints
            new(Texts.Print4R, 6, 4, 0.12),
            new(Texts.Print5R, 7, 5, 0.12),
            new(Texts.Print6R, 8, 6, 0.15),
            new(Texts.Print8R, 10, 8, 0.2),
            new(Texts.Print10R, 12, 10, 0.25),
            new(Texts.Print11R, 14, 11, 0.25),
            new(Texts.Print12R, 16, 12, 0.25),
            new(Texts.Print14R, 17, 14, 0.25),
            new(Texts.Print16R, 20, 16, 0.25),
            new(Texts.Print20R, 24, 20, 0.25),
            new(Texts.Print24R, 30, 24, 0.25),

            // A-Series (ISO 216)
            new(Texts.PrintA4, 11.69, 8.27),
            new(Texts.PrintA3, 16.54, 11.69),
            new(Texts.PrintA2, 23.39, 16.54),
            new(Texts.PrintA1, 33.11, 23.39),
            new(Texts.PrintA0, 46.81, 33.11),

            // US Standard Paper Sizes
            new(Texts.PrintLetter, 11, 8.5),
            new(Texts.PrintLegal, 14, 8.5),
            new(Texts.PrintTabloid, 17, 11),

            // Passport & Visa Photos
            new(Texts.PrintPassportUS, 2, 2, 0.08),
            new(Texts.PrintVisaUS, 2, 2, 0.08),
            new(Texts.PrintPassportUK, 1.77, 1.38, 0.08),
            new(Texts.PrintPassportEU, 1.77, 1.38, 0.08),
            new(Texts.PrintPassportIndia, 2, 2, 0.08),
            new(Texts.PrintPassportChina, 1.89, 1.3, 0.08),
            new(Texts.PrintPassportCanada, 2.76, 1.97, 0.08)
        ];

        /// <summary>
        /// True if the print has these edges, in either order.
        /// </summary>
        public bool HasEdges(double edge1, double edge2) =>
            (longEdgeInInch == edge1 && shortEdgeInInch == edge2) || (longEdgeInInch == edge2 && shortEdgeInInch == edge1);

        /// <summary>
        /// Retrieves the common print size name based on given dimensions.
        /// </summary>
        /// <param name="longEdge">The longer edge of the print.</param>
        /// <param name="shortEdge">The shorter edge of the print.</param>
        /// <returns>
        /// The corresponding common name if found, otherwise "Unknown Size".
        /// </returns>
        public static string GetNameFromDimensions(double longEdge, double shortEdge)
        {
            var match = GetCommonPrintDimensions().FirstOrDefault(p => p.HasEdges(longEdge, shortEdge));

            return match?.commonName ?? Texts.PrintCustom;
        }

    }

    /// <summary>
    /// Helper class to calculate output dimensions based on the provided settings.
    /// </summary>
    public static class DimensionHelper
    {
        /// <summary>
        /// Calculates the output dimensions based on the provided output settings.
        /// This method ensures correct aspect ratio preservation and handles various dimension strategies.
        /// </summary>
        /// <param name="outputSettings">Output settings containing dimension reduction strategies.</param>
        /// <param name="originalWidth">Original image width in pixels.</param>
        /// <param name="originalHeight">Original image height in pixels.</param>
        /// <returns>A tuple representing the new height and width.</returns>
        public static (uint height, uint width) GetOutputDimensions(OutputSettings outputSettings, uint originalHeight, uint originalWidth)
        {
            // Ensure valid input dimensions
            if (originalWidth <= 0 || originalHeight <= 0)
                return (0, 0); // Invalid image size, return zero dimensions safely

            uint newHeight = originalHeight;
            uint newWidth = originalWidth;

            // Ensure valid primary edge length
            uint primaryEdge = Math.Max(1, outputSettings.PrimaryEdgeLength);

            switch (outputSettings.DimensionStrategy)
            {
                case DimensionReductionStrategy.Percentage:
                    // Reduce both dimensions by the given percentage
                    double scale = outputSettings.PercentageOfLongEdge / 100.0;
                    newWidth = (uint)Math.Round(originalWidth * scale);
                    newHeight = (uint)Math.Round(originalHeight * scale);
                    break;

                case DimensionReductionStrategy.LongEdge:
                    uint maxLongEdge = primaryEdge;
                    uint longEdge = Math.Max(originalWidth, originalHeight);
                    if (longEdge > maxLongEdge)
                    {
                        double ratio = (double)maxLongEdge / longEdge;
                        newWidth = (uint)Math.Round(originalWidth * ratio);
                        newHeight = (uint)Math.Round(originalHeight * ratio);
                    }
                    break;

                case DimensionReductionStrategy.MaxHeight:
                    if (originalHeight > primaryEdge)
                    {
                        newHeight = primaryEdge;
                        newWidth = Math.Max(1, (uint)Math.Round((double)originalWidth / originalHeight * newHeight));
                    }
                    break;

                case DimensionReductionStrategy.MaxWidth:
                    if (originalWidth > primaryEdge)
                    {
                        newWidth = primaryEdge;
                        newHeight = Math.Max(1, (uint)Math.Round((double)originalHeight / originalWidth * newWidth));
                    }
                    break;

                case DimensionReductionStrategy.FixedHeight:
                    newHeight = primaryEdge;
                    newWidth = Math.Max(1, (uint)Math.Round((double)originalWidth / originalHeight * newHeight));
                    break;

                case DimensionReductionStrategy.FixedWidth:
                    newWidth = primaryEdge;
                    newHeight = Math.Max(1, (uint)Math.Round((double)originalHeight / originalWidth * newWidth));
                    break;

                case DimensionReductionStrategy.FitInFrame:
                case DimensionReductionStrategy.FixedInFrame:
                    {
                        // Convert inches to pixels (300 DPI standard)
                        uint marginPixels = Math.Max(0, (uint)(outputSettings.PrintDimension.Margin * 300));
                        uint primaryEdgePixels = Math.Max(1, (uint)((outputSettings.PrintDimension.LongEdgeInInch - outputSettings.PrintDimension.Margin) * 300));
                        uint secondaryEdgePixels = Math.Max(1, (uint)((outputSettings.PrintDimension.ShortEdgeInInch - outputSettings.PrintDimension.Margin) * 300));

                        if (originalWidth > originalHeight) // Landscape
                        {
                            newWidth = (outputSettings.DimensionStrategy == DimensionReductionStrategy.FitInFrame)
                                ? Math.Min(primaryEdgePixels, originalWidth)  // No upscaling for FitInFrame
                                : primaryEdgePixels; // Always scale for FixedInFrame

                            newHeight = Math.Max(1, (uint)Math.Round((double)originalHeight / originalWidth * newWidth));

                            if (newHeight > secondaryEdgePixels)
                            {
                                newHeight = secondaryEdgePixels;
                                newWidth = Math.Max(1, (uint)Math.Round((double)originalWidth / originalHeight * newHeight));
                            }
                        }
                        else // Portrait
                        {
                            newHeight = (outputSettings.DimensionStrategy == DimensionReductionStrategy.FitInFrame)
                                ? Math.Min(primaryEdgePixels, originalHeight)  // No upscaling for FitInFrame
                                : primaryEdgePixels; // Always scale for FixedInFrame

                            newWidth = Math.Max(1, (uint)Math.Round((double)originalWidth / originalHeight * newHeight));

                            if (newWidth > secondaryEdgePixels)
                            {
                                newWidth = secondaryEdgePixels;
                                newHeight = Math.Max(1, (uint)Math.Round((double)originalHeight / originalWidth * newWidth));
                            }
                        }
                    }
                    break;

                default:
                    // Keep original dimensions (KeepSame strategy)
                    break;
            }

            // Ensure at least 1 pixel in each dimension
            if (newWidth < 1) newWidth = 1;
            if (newHeight < 1) newHeight = 1;

            return (newHeight, newWidth);
        }
    }
}
