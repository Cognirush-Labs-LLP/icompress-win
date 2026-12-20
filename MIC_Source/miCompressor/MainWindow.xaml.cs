using miCompressor.core;
using miCompressor.ui;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace miCompressor
{
    /// <summary>
    /// An empty window that can be used on its own or navigated to within a Frame.
    /// </summary>
    public sealed partial class MainWindow : Window
    {
        public MainWindow()
        {
            this.InitializeComponent();
            PersistentSettings.RestoreWindowSize(this);

            this.Title = $"Mass Image Compressor {CodeConsts.ShortVersion}";
            this.AppWindow.SetIcon("Assets/mic_win_4.ico");

            this.Content = new MasterView { Language = AppLanguage.Shown };
            TextFitCheck.StartIfAsked(this);

            this.SizeChanged += (sender, args) => PersistentSettings.SaveWindowSize(this);
            this.Closed += MainWindow_Closed;


#if DEBUG
            AppWindow.Resize(new Windows.Graphics.SizeInt32(1024, 768));
#endif
        }
                
        private void MainWindow_Closed(object sender, WindowEventArgs args)
        {
            PersistentSettings.CleanupSizeCapture();
            // Clean up throttle timers on window close.
            ThrottleTask.Clear();
#if DEBUG
            App.OutputSettingsInstance.SaveForFuture();
#endif
        }
    }
}
