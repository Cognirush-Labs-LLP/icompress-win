using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using miCompressor.core; // Assuming FileInfo is defined here
using System;
using Windows.Foundation;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml.Media.Imaging;
using System.Diagnostics;
using Microsoft.UI.Xaml.Data;
using System.Collections.Generic;
using miCompressor.ui.common;

namespace miCompressor.ui
{
    /// <summary>
    /// A custom control that conditionally loads an Image.
    /// Conditions: Can be specified as in 'Show' property. Removed Bitmap source if not in view. 
    /// </summary>
    public partial class ImageThumbnailView : ContentControl
    {

        private bool debugThisClass = true;

#if DEBUG
        /// <summary>
        /// for debug purpose ONLY. This will not be available in 'Release' build. 
        /// </summary>
        public string fileName = "";
#endif

        // DependencyProperty for FileInfo.
        public static readonly DependencyProperty FileInfoProperty =
            DependencyProperty.Register(nameof(MediaFileInfo), typeof(MediaFileInfo), typeof(ImageThumbnailView),
                new PropertyMetadata(null, OnFileInfoChanged));

        // DependencyProperty for Show.
        public static readonly DependencyProperty ShowProperty =
            DependencyProperty.Register(nameof(Show), typeof(bool), typeof(ImageThumbnailView),
                new PropertyMetadata(false, OnShowChanged));

        public MediaFileInfo FileInfo
        {
            get => (MediaFileInfo)GetValue(FileInfoProperty);
            set => SetValue(FileInfoProperty, value);
        }

        public bool Show
        {
            get => (bool)GetValue(ShowProperty);
            set => SetValue(ShowProperty, value);
        }

        // Optional: if you want to disable auto-loading behavior.
        public static readonly DependencyProperty AutoLoadOnVisibleProperty =
            DependencyProperty.Register(nameof(AutoLoadOnVisible), typeof(bool), typeof(ImageThumbnailView),
                new PropertyMetadata(true));

        public bool AutoLoadOnVisible
        {
            get => (bool)GetValue(AutoLoadOnVisibleProperty);
            set => SetValue(AutoLoadOnVisibleProperty, value);
        }

        public int CurrentYLocation = 0;
        public bool VisibleInLastCheck = false;
        public bool ImagePopulatedInAnticipation = false;

        public ImageThumbnailView()
        {
            // Subscribe to Loaded/Unloaded to attach/detach event handlers.
            this.Loaded += ImageThumbnailView_Loaded;
            this.Unloaded += ImageThumbnailView_Unloaded;
        }

        private static void OnFileInfoChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var control = (ImageThumbnailView)d;
            control._image = null; // The list reuses rows: start over, or the previous file's thumbnail and size stay.
            control.Refresh();
        }

        private static void OnShowChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((ImageThumbnailView)d).Refresh();
        }

        private void Refresh()
        {
            UpdateContent();
            if (Show)
                this.LayoutUpdated += OnLaidOutAfterRefresh;
        }

        /// <summary>
        /// Thumbnails have no position until they are laid out, so only now can the visible ones be found and filled.
        /// </summary>
        private void OnLaidOutAfterRefresh(object sender, object e)
        {
            this.LayoutUpdated -= OnLaidOutAfterRefresh;
            ImageThumbnailViewVisibilityManager.FindAndUpdateElementVisibility();
        }

        private void ImageThumbnailView_Loaded(object sender, RoutedEventArgs e)
        {
            ImageThumbnailViewVisibilityManager.Add(this);
        }

        private void ImageThumbnailView_Unloaded(object sender, RoutedEventArgs e)
        {
            //ImageThumbnailViewVisibilityManager.Remove(this);
            ScrollLookerForOtherBrothers = false;
            this.LayoutUpdated -= ImageThumbnailView_EffectiveViewportChanged;
        }

        public bool ScrollLookerForOtherBrothers = false;

        /// <summary>
        /// This method looks for scroll event. This thumb is most probably selected to look for scroll event on behalf of all Thumbs because this is a visible thumb hence will not miss layout updated event. 
        /// </summary>
        public void KeepLookingForScrollEven()
        {
            ScrollLookerForOtherBrothers = true;
            this.EffectiveViewportChanged += ImageThumbnailView_EffectiveViewportChanged;
        }

        public void StopLookingForScrollEvent()
        {
            ScrollLookerForOtherBrothers = false;
            this.EffectiveViewportChanged -= ImageThumbnailView_EffectiveViewportChanged;
        }

        private void ImageThumbnailView_EffectiveViewportChanged(object sender, object e)
        {
            //ImageThumbnailViewVisibilityManager.Add(this); // HACK: We are not getting Unlaoded and Loaded consistantly.
            if (ScrollLookerForOtherBrothers)
                ImageThumbnailViewVisibilityManager.FindAndUpdateElementVisibility();
        }


        /// <summary>
        /// Determines if this control is currently within the visible viewport of its parent ScrollViewer.
        /// </summary>
        /// <returns>True if in view, false otherwise.</returns>
        public bool IsInView()
        {
            try
            {
                if (this.ActualWidth == 0 || this.ActualHeight == 0)
                {
                    VisibleInLastCheck = false;
                    return false;
                }
#if DEBUG
                if (FileInfo != null)
                    fileName = FileInfo.ShortName; //for debug (breakpoint)
#endif
                // Transform element bounds to window coordinates.
                GeneralTransform elementTransform = this.TransformToVisual(App.MainWindow.Content);


                Rect elementRect = elementTransform.TransformBounds(new Rect(0, 0, this.ActualWidth, this.ActualHeight));

                CurrentYLocation = (int)elementRect.Y;

                var isInView = RectIntersects(elementRect, App.MainWindow.Bounds);

                Debug.WriteLineIf(debugThisClass, $"{FileInfo.ShortName} is at {CurrentYLocation} so will be visible: {isInView}");

                VisibleInLastCheck = isInView;

                if(isInView)
                    UpdateContent();

                return isInView;
            }
            catch (Exception)
            {
                // In case transformation fails, assume visible.
                return true;
            }
        }

        public void RecalculateY()
        {
            IsInView(); // we can further optimize this but not required at present. 
        }

        private bool RectIntersects(Windows.Foundation.Rect rect1, Windows.Foundation.Rect rect2)
        {
            return rect1.X < rect2.X + rect2.Width &&
                   rect1.X + rect1.Width > rect2.X &&
                   rect1.Y < rect2.Y + rect2.Height &&
                   rect1.Y + rect1.Height > rect2.Y;
        }


        private Image _image = null;
        private object UpdateContentLock = new();

        /// <summary>
        /// Updates the Content of the control based on the Show flag and FileInfo.
        /// </summary>
        public void UpdateContent(bool forceAddThumbnailInAnticipation = false)
        {

            // Only create the Image control (and thus invoke FileInfo.Thumbnail) when Show is true.
            if (this.FileInfo == null || !this.Show)
            {
                this.Content = null;
                return;
            }
            //ThrottleTask.Add(100, FileInfo.FilePath + "UpdateContent", () =>
            {
                var thumbSize = this.FileInfo.ThumbnailSize;

                if (_image == null)
                {
                    _image = new Image
                    {
                        Stretch = Stretch.Uniform,
                        IsHitTestVisible = false,
                        Width = thumbSize,
                        Height = thumbSize,
                        HorizontalAlignment = HorizontalAlignment.Center
                    };
                }
                this.Content = _image; // Even for a hidden row: without content it has no size, and would never count as visible.

                if (!VisibleInLastCheck && !forceAddThumbnailInAnticipation)
                {
                    Debug.WriteLineIf(debugThisClass, $"{FileInfo.ShortName} is hidden.");
                    _image.Source = null;
                    return;
                }

                if (this.FileInfo.FileSize > 50 * 1024) // don't bother creating and caching thumbs for smaller images.  
                {
                    if (this.FileInfo.Thumbnail == null && _image.GetBindingExpression(Image.SourceProperty) == null)
                    {
                        BindToThumbnail(_image, this.FileInfo);
                        Debug.WriteLineIf(debugThisClass, $"{FileInfo.ShortName} is is assigned with Binding.");

                    }
                    else if (this.FileInfo.Thumbnail != null && _image.Source != this.FileInfo.Thumbnail) // to reduce UI updates
                    {
                        _image.Source = this.FileInfo.Thumbnail;
                        Debug.WriteLineIf(debugThisClass, $"{FileInfo.ShortName} is is assigned with Thumb (without Binding).");
                    }
                }
                else if (_image.Source == null && _image.GetBindingExpression(Image.SourceProperty) == null)
                {
                    var image = _image;
                    var fileInfo = this.FileInfo;
                    var original = new BitmapImage(new Uri(fileInfo.FilePath));
                    original.ImageFailed += (_, _) => BindToThumbnail(image, fileInfo); // WinUI can't decode every format, such as JPEG XL.
                    image.Source = original;
                }
                Debug.WriteLineIf(debugThisClass, $"{FileInfo.ShortName} is shown.");
            }
            //, true);
        }

        internal static void BindToThumbnail(Image image, MediaFileInfo fileInfo)
        {
            image.SetBinding(Image.SourceProperty, new Binding
            {
                Source = fileInfo,
                Path = new PropertyPath(nameof(MediaFileInfo.Thumbnail)),
                Mode = BindingMode.OneWay
            });
        }
    }
}
