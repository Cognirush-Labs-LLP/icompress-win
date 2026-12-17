using miCompressor.core;
using miCompressor.ui.viewmodel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Navigation;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Threading.Tasks;
using Windows.Foundation;
using Windows.Foundation.Collections;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace miCompressor.ui
{
    /// <summary>
    /// An empty page that can be used on its own or navigated to within a Frame.
    /// </summary>
    public sealed partial class ErrorAndWarnings : UserControl
    {
        WarningViewModel vm = new WarningViewModel();

        /// <summary>
        /// Gets or sets which messages are listed.
        /// </summary>
        public WarningKind Kind
        {
            get => (WarningKind)GetValue(KindProperty);
            set => SetValue(KindProperty, value);
        }

        private static void OnKindChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((ErrorAndWarnings)d).vm.Kind = (WarningKind)e.NewValue;
        }

        /// <summary>
        /// Identifies the <see cref="Kind"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty KindProperty =
            DependencyProperty.Register("Kind", typeof(WarningKind), typeof(ErrorAndWarnings), new PropertyMetadata(WarningKind.PreCompression, OnKindChanged));

        public ErrorAndWarnings()
        {
            this.InitializeComponent();
        }

        private void CopyToClipboardButton_Click(object sender, RoutedEventArgs e)
        {
            Task.Delay(100).ContinueWith(_ => UIThreadHelper.RunOnUIThread(() =>
            {
                CopyToClipboardIcon.Glyph = "\uE930";
            }));

            Task.Delay(2000).ContinueWith(_ => UIThreadHelper.RunOnUIThread(() =>
            {
                CopyToClipboardIcon.Glyph = "\uE8C8";
            }));

            ClipboardHelper.CopyToClipboard(vm.GetText());
        }
    }
}
