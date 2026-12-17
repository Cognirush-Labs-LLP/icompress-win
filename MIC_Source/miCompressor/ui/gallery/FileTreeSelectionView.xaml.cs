using miCompressor.core;
using miCompressor.ui.viewmodel;
using miCompressor.viewmodel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using System;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Windows.Input;
using Windows.Foundation;
using Windows.Graphics;
using Windows.System;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace miCompressor.ui
{
    [WinRT.GeneratedBindableCustomProperty] // {Binding} to its commands through BindingProxy
    public sealed partial class FileTreeSelectionView : UserControl
    {
        public GroupedImageGalleryViewModel ViewModel { get; } = new GroupedImageGalleryViewModel();
        public MasterState CurrentState => App.CurrentState;
        public FileTreeSelectionView ThisObj => this;


        /// <summary>
        /// Gets or sets the selected path.
        /// </summary>
        public SelectedPath SelectedPath
        {
            get => (SelectedPath)GetValue(SelectedPathProperty);
            set => SetValue(SelectedPathProperty, value);
        }

        private static void OnSelectedPathChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var control = (FileTreeSelectionView)d;
            if (e.NewValue is SelectedPath newPath)
            {
                if (newPath == null)
                    return;
                control.ViewModel.LoadData(newPath);
                //System.Diagnostics.Debug.WriteLine($"Loaded Data for: {newPath.DisplayName}");
            }
        }

        /// <summary>
        /// Identifies the <see cref="SelectedPath"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty SelectedPathProperty =
            DependencyProperty.Register("SelectedPath", typeof(SelectedPath), typeof(FileTreeSelectionView), new PropertyMetadata(null, OnSelectedPathChanged));

        public FileTreeSelectionView()
        {
            ViewModel.IsTreeView = true;
            this.InitializeComponent();
            this.DataContext = this;

            Loaded += OnLoaded;
            Unloaded += OnUnloaded;
        }

        #region Treeview height
        private const double BottomMargin = 120;
        private double _lastAppliedMaxHeight = -1;
        private bool _inUpdate;

        
        private ScrollViewer _parentScroll;

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            // Prefer SizeChanged over LayoutUpdated to avoid tight loops
            this.SizeChanged += OnAnySizeChanged;
            TreeContainer.SizeChanged += OnAnySizeChanged; // your Grid x:Name="TreeContainer"

            if (App.MainWindow is Window w)
                w.SizeChanged += OnWindowSizeChanged;

            _parentScroll = FindAncestorScrollViewer(this);
            if (_parentScroll != null)
                _parentScroll.ViewChanged += OnParentScrollChanged;

            UpdateTreeMaxHeight();
        }

        private void OnUnloaded(object sender, RoutedEventArgs e)
        {
            this.SizeChanged -= OnAnySizeChanged;
            TreeContainer.SizeChanged -= OnAnySizeChanged;

            if (App.MainWindow is Window w)
                w.SizeChanged -= OnWindowSizeChanged;

            if (_parentScroll != null)
            {
                _parentScroll.ViewChanged -= OnParentScrollChanged;
                _parentScroll = null;
            }
        }

        private void OnAnySizeChanged(object sender, SizeChangedEventArgs e) => UpdateTreeMaxHeight();
        private void OnWindowSizeChanged(object sender, WindowSizeChangedEventArgs e) => UpdateTreeMaxHeight();
        private void OnParentScrollChanged(object sender, ScrollViewerViewChangedEventArgs e) => UpdateTreeMaxHeight();

        bool _getScrollbar = false;

        private void UpdateTreeMaxHeight()
        {
            if (_inUpdate) return;
            _inUpdate = true;

            /*if(_getScrollbar == false)
            {
                try
                {
                    int bigNoScrollHeight = 100 * 1000;
                    if (_lastAppliedMaxHeight != bigNoScrollHeight)
                    {
                        SelectedPathTreeView.MaxHeight = bigNoScrollHeight;
                        _lastAppliedMaxHeight = bigNoScrollHeight;
                    }
                    return;
                }
                finally
                {
                    _inUpdate = false;
                }
            }*/

            try
            {
                if (SelectedPathTreeView == null || App.MainWindow is not Window win) return;
                if (win.Content is not FrameworkElement windowRoot) return;

                // Window client height (DIPs)
                SizeInt32 client = win.AppWindow?.ClientSize ?? new SizeInt32(1200, 800);
                double windowClientHeight = client.Height;

                if (_parentScroll != null)
                    windowClientHeight -= _parentScroll.TransformToVisual(windowRoot).TransformPoint(new Point(0, 0)).Y;


                // Y of TreeView relative to window content root
                GeneralTransform t = SelectedPathTreeView.TransformToVisual(windowRoot);
                Point topLeft = t.TransformPoint(new Point(0, 0));
                double y = topLeft.Y;

                // Compute target; clamp & stabilize to integer to avoid 1px oscillations
                double target = Math.Max(300, Math.Floor(windowClientHeight - BottomMargin));

                // Only set when it actually changes by >= 1 px
                if (Math.Abs(target - _lastAppliedMaxHeight) >= 5)
                {
                    SelectedPathTreeView.MaxHeight = target;
                    _lastAppliedMaxHeight = target;
                }
            }
            catch
            {
                // Transform can throw during early template churn; ignore and next event will retry
            }
            finally
            {
                _inUpdate = false;
            }
            /*
            if (_inUpdate) return;
                _inUpdate = true;
            ThrottleTask.Add(2000, "FileTreeSelectionView_SelectedPathTreeView_UpdateTreeMaxHeight", () => {
                
                try
                {
                    if (SelectedPathTreeView == null || App.MainWindow is not Window win) return;
                    if (win.Content is not FrameworkElement windowRoot) return;

                    // Window client height (DIPs)
                    SizeInt32 client = win.AppWindow?.ClientSize ?? new SizeInt32(1200, 800);
                    double windowClientHeight = client.Height;

                    if (_parentScroll != null)
                        windowClientHeight -= _parentScroll.TransformToVisual(windowRoot).TransformPoint(new Point(0, 0)).Y;


                    // Y of TreeView relative to window content root
                    GeneralTransform t = SelectedPathTreeView.TransformToVisual(windowRoot);
                    Point topLeft = t.TransformPoint(new Point(0, 0));
                    double y = topLeft.Y;

                    // Compute target; clamp & stabilize to integer to avoid 1px oscillations
                    double target = Math.Max(300, Math.Floor(windowClientHeight - BottomMargin));

                    // Only set when it actually changes by >= 1 px
                    if (Math.Abs(target - _lastAppliedMaxHeight) >= 5)
                    {
                        SelectedPathTreeView.MaxHeight = target;
                        _lastAppliedMaxHeight = target;
                    }
                }
                catch
                {
                    // Transform can throw during early template churn; ignore and next event will retry
                }
                finally
                {
                    _inUpdate = false;
                }
            }, shouldRunInUI: true);
            */ 
        }

        [DynamicDependency(DynamicallyAccessedMemberTypes.All, typeof(ScrollViewer))] // Native AOT drops the type otherwise, and the cast never matches.
        private static ScrollViewer FindAncestorScrollViewer(DependencyObject start)
        {
            for (DependencyObject d = start; d != null; d = VisualTreeHelper.GetParent(d))
                if (d is ScrollViewer sv) return sv;
            return null;
        }

        /*private void SelectedPathTreeView_Expanding(TreeView sender, TreeViewExpandingEventArgs args)
        {
            // TreeViewNode for the row being expanded
            var node = args.Node;

            // 1) Count immediate UI children that will be realized
            int uiChildCount = node?.Children?.Count ?? 0;

            // 2) (Optional) Count from your model if you need the data-side number
            var model = node?.Content as miCompressor.ui.viewmodel.ImageTreeNode;
            int modelChildCount = model?.FilteredChildren?.Count ?? 0;

            System.Diagnostics.Debug.WriteLine(
                $"Expanding: {model?.ShortName} | UI children: {uiChildCount} | Model children: {modelChildCount}");

            int visibleRows = CountLogicallyVisibleWholeTree();
            System.Diagnostics.Debug.WriteLine($"Expanded nodes in entire tree (pre-expand): {visibleRows}");

            _getScrollbar = ((modelChildCount + visibleRows) > 100);
        }


        private void SelectedPathTreeView_Collapsed(TreeView sender, TreeViewCollapsedEventArgs args)
        {
            int visibleRows = CountLogicallyVisibleWholeTree();
            System.Diagnostics.Debug.WriteLine($"Expanded nodes in entire tree (pre-expand): {visibleRows}");
            _getScrollbar = visibleRows > 100;
        }

        // Count expanded nodes under a given node (includes that node if expanded)
        private static int CountExpandedSubtree(TreeViewNode node)
        {
            if (node == null) return 0;
            int total = node.IsExpanded ? 1 : 0;
            for (int i = 0; i < node.Children.Count; i++)
                total += CountExpandedSubtree(node.Children[i]);
            return total;
        }


        private static int CountLogicallyVisibleFromNode(TreeViewNode node)
        {
            if (node == null) return 0;

            int total = 1; // the node itself is visible once its parent path is expanded

            if (node.IsExpanded)
            {
                var children = node.Children;
                for (int i = 0; i < children.Count; i++)
                    total += CountLogicallyVisibleFromNode(children[i]);
            }

            return total;
        }

        private int CountLogicallyVisibleWholeTree()
        {
            var roots = SelectedPathTreeView?.RootNodes;
            if (roots == null || roots.Count == 0) return 0;

            int total = 0;
            for (int i = 0; i < roots.Count; i++)
                total += CountLogicallyVisibleFromNode(roots[i]);

            return total;
        }*/


        #endregion

        private void SelectedPathTreeView_DragStarting(UIElement sender, DragStartingEventArgs e)
        {
            e.Cancel = true;
        }

        private void SelectedPathTreeView_DragOver(object sender, DragEventArgs e)
        {
            e.AcceptedOperation = Windows.ApplicationModel.DataTransfer.DataPackageOperation.None;
            e.Handled = true;
        }

        private void SelectedPathTreeView_Drop(object sender, DragEventArgs e)
        {
            e.Handled = true;
        }


        private void OnCheckBoxClicked(object sender, RoutedEventArgs e)
        {
            if (sender is CheckBox checkBox && checkBox.DataContext is ImageTreeNode node)
            {
                node.IsIncluded = !node.IsIncluded; // Toggle selection without using SelectionState
            }
        }

        private ImageTreeNode _selectedNode; // Stores the last right-clicked folder node

        private void FolderTreeView_RightTapped(object sender, RightTappedRoutedEventArgs e)
        {
            if (e.OriginalSource is FrameworkElement element && element.DataContext is ImageTreeNode node)
            {
                _selectedNode = node;
            }
        }

        private async void OpenFolderInExplorer_Click(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
        {
            if (_selectedNode != null)
            {
                await Launcher.LaunchFolderPathAsync(PathHelper.GetFolderPath(_selectedNode.FullPath));
            }
        }

        // Open Image with Default Viewer
        private async void OpenFile_Click(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
        {
            if (_selectedNode != null && File.Exists(_selectedNode.Name))
            {
                await Launcher.LaunchFolderPathAsync(PathHelper.GetFolderPath(_selectedNode.FullPath));
            }
        }

        private void OpenCompressionPreview(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
        {
            if (_selectedNode != null)
            {
                var mediaInfo = _selectedNode.GetAnyMediaInfo(_selectedNode);
                if (mediaInfo != null)
                {
                    App.CurrentState.SelectedImageForPreview = mediaInfo;
                    App.CurrentState.ShowPreview = true;
                }
            }
        }

        #region Image Flyout

        private void Image_PointerEntered(object sender, PointerRoutedEventArgs e)
        {
            if (!CurrentState.ShowImageIconInFileSelectionTreeViewWhenMouseHovers)
                return; //do not display hover thumbnail if showing image in the treeview.

            if (sender is FrameworkElement parent && parent.DataContext is ImageTreeNode node)
            {
                if (node.FileInfo == null)
                    return;
                var flyout = FlyoutBase.GetAttachedFlyout(parent); // Not cast to Flyout: native AOT drops that type, so the cast gives null.
                if (flyout.IsOpen) return;
                flyout.ShowAt(parent);
            }
            e.Handled = true;
            System.Diagnostics.Debug.WriteLine("Pinter Entered");
        }

        private async void Image_PointerExited(object sender, PointerRoutedEventArgs e)
        {
            if (!CurrentState.ShowImageIconInFileSelectionTreeViewWhenMouseHovers)
                return; //do not display hover thumbnail if showing image in the treeview.

            if (sender is FrameworkElement parent)
            {
                ThrottleTask.Add(110, "FileTreeSelectionView_Image_PointerExited", () =>
                {
                    FlyoutBase.GetAttachedFlyout(parent)?.Hide();
                }, shouldRunInUI: true);
            }
            e.Handled = true;

            System.Diagnostics.Debug.WriteLine("Pinter EXITED");
        }

        /// <summary>
        /// WinUI can't decode every format, such as JPEG XL, so show the generated thumbnail instead.
        /// </summary>
        private void PreviewImage_ImageFailed(object sender, ExceptionRoutedEventArgs e)
        {
            var image = (Image)sender;
            ImageThumbnailView.BindToThumbnail(image, (MediaFileInfo)image.Tag);
        }

        private void Image_PointerMoved(object sender, PointerRoutedEventArgs e)
        {
            e.Handled = true;
        }

        #endregion

        public ICommand ShowPreviewCommand => new RelayCommand<object>(param =>
        {
            if (param as MediaFileInfo == null)
                return;

            CurrentState.SelectedImageForPreview = param as MediaFileInfo;
            CurrentState.ShowPreview = true;
        });

        public ICommand ShowEditCommand => new RelayCommand<object>(async param =>
        {
            if (param is MediaFileInfo media)
                await CurrentState.TryOpenEditAsync(media);
        });

        public ICommand ShowAnyPreviewCommand => new RelayCommand<object>(param =>
        {
            if (param as ImageTreeNode != null)
            {
                var node = param as ImageTreeNode;
                var mediaInfo = node.GetAnyMediaInfo(node);
                if (mediaInfo != null)
                {
                    App.CurrentState.SelectedImageForPreview = mediaInfo;
                    App.CurrentState.ShowPreview = true;
                }
            }
        });

    }
}
