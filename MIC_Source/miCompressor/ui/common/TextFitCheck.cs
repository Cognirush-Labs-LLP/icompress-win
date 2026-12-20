using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Resources;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;

namespace miCompressor.ui;

/// <summary>
/// For checking translations. When the environment variable MIC_TEXT_FIT_LOG names a file, the app writes to it every
/// text from lang\meta.csv that doesn't fit where it's shown, such as a cut-off check box or a dropdown's chosen item.
/// A text set to end with "..." when it's too long isn't checked: that was chosen for its place.
/// Users never set the variable: the driver of the run-mass-image-compressor skill does, and lang-check.ps1 reads the file.
/// </summary>
internal static class TextFitCheck
{
    private const double Tolerance = 2; // pixels, for small differences in how the copy and the shown text measure

    private static string s_log = "";
    private static readonly List<(string Key, Regex Pattern)> s_known = [];
    private static readonly Dictionary<string, string?> s_keyOfText = [];
    private static readonly HashSet<string> s_reported = [];
    private static HashSet<string> s_seenLastTime = [];

    public static void StartIfAsked(Window window)
    {
        string? log = Environment.GetEnvironmentVariable("MIC_TEXT_FIT_LOG");
        if (string.IsNullOrEmpty(log)) return;
        s_log = log;
        File.AppendAllText(s_log, "", Encoding.UTF8); // the file exists from the start, so a reader can tell the check runs

        // English first, so that a translation the same as the English is found under the English's key.
        var resources = new ResourceManager("miCompressor.core.Texts", typeof(TextFitCheck).Assembly);
        foreach (CultureInfo culture in new[] { CultureInfo.InvariantCulture, CultureInfo.CurrentUICulture })
        {
            ResourceSet? set = resources.GetResourceSet(culture, true, false);
            if (set is null) continue;
            foreach (DictionaryEntry entry in set)
            {
                if (entry.Value is not string text || string.IsNullOrWhiteSpace(text)) continue;
                // A value put in by code, such as {0}, can be any text.
                string pattern = Regex.Replace(Regex.Escape(text.Trim()), @"\\\{\d+}", ".*");
                s_known.Add(((string)entry.Key, new Regex("^" + pattern + "$", RegexOptions.Singleline)));
            }
        }

        var timer = window.DispatcherQueue.CreateTimer();
        timer.Interval = TimeSpan.FromMilliseconds(500);
        timer.Tick += (_, _) =>
        {
            try { Check(window); }
            catch (Exception e)
            {
                // Written to the log, so that a broken check isn't taken for texts that all fit.
                timer.Stop();
                File.AppendAllText(s_log, $"CHECK FAILED\t{e}\n", Encoding.UTF8);
            }
        };
        timer.Start();
    }

    private static void Check(Window window)
    {
        if (window.Content is not UIElement content || content.XamlRoot is null) return;
        var seen = new HashSet<string>();
        Walk(content, content, seen);
        // Menus, dropdown lists, dialogs and tooltips each have their own tree.
        foreach (Popup popup in VisualTreeHelper.GetOpenPopupsForXamlRoot(content.XamlRoot))
        {
            if (popup.Child is UIElement child) Walk(child, child, seen);
        }
        // A problem seen only once can be an opening animation, so only one seen in two checks in a row is written.
        foreach (string line in seen)
        {
            if (s_seenLastTime.Contains(line) && s_reported.Add(line)) File.AppendAllText(s_log, line + "\n", Encoding.UTF8);
        }
        s_seenLastTime = seen;
    }

    private static void Walk(DependencyObject element, UIElement root, HashSet<string> seen)
    {
        if (element is UIElement ui && (ui.Visibility != Visibility.Visible || ui.Opacity == 0)) return;
        if (element is TextBlock text && Problem(text, root) is string line) seen.Add(line);
        int count = VisualTreeHelper.GetChildrenCount(element);
        for (int i = 0; i < count; i++) Walk(VisualTreeHelper.GetChild(element, i), root, seen);
    }

    /// <summary>The log line for a text that doesn't fit, or null.</summary>
    private static string? Problem(TextBlock text, UIElement root)
    {
        if (string.IsNullOrWhiteSpace(text.Text) || text.ActualWidth <= 0 || text.ActualHeight <= 0) return null;
        // Ending a long text with "..." was chosen for this place, such as the closed print size dropdown.
        if (text.TextTrimming != TextTrimming.None) return null;
        string? key = KeyOf(text.Text);
        if (key is null) return null; // a file name, a number or other text that isn't translated

        // The space it was given, and how much of that its ancestors leave on screen.
        Rect slot = LayoutInformation.GetLayoutSlot(text);
        double width = Math.Min(text.ActualWidth, slot.Width - text.Margin.Left - text.Margin.Right);
        double height = Math.Min(text.ActualHeight, slot.Height - text.Margin.Top - text.Margin.Bottom);
        double visible = Math.Min(width, VisibleWidth(text, width, root));
        if (visible <= 0) return null; // hidden, such as in a container the app shrinks to nothing, not cut off

        // The same text, measured with all the room it wants.
        var copy = new TextBlock
        {
            Text = text.Text,
            FontFamily = text.FontFamily,
            FontSize = text.FontSize,
            FontWeight = text.FontWeight,
            FontStyle = text.FontStyle,
            FontStretch = text.FontStretch,
            CharacterSpacing = text.CharacterSpacing,
            LineHeight = text.LineHeight,
            TextWrapping = text.TextWrapping,
            Language = text.Language,
        };
        bool wraps = text.TextWrapping != TextWrapping.NoWrap;
        // Measured at exactly the shown width, the copy can wrap a line early, so it gets the tolerance as well.
        copy.Measure(new Size(wraps ? width + Tolerance : double.PositiveInfinity, double.PositiveInfinity));
        Size wanted = copy.DesiredSize;

        string? problem = null;
        if (wanted.Width > visible + Tolerance) problem = Px($"needs {wanted.Width:0} px wide, has {visible:0}");
        else if (wraps && wanted.Height > height + Tolerance) problem = Px($"needs {wanted.Height:0} px high, has {height:0}");
        if (problem is null) return null;
        return $"{key}\t{text.Text.Replace("\r", "").Replace("\n", "\\n")}\t{problem}\t{Where(text)}";
    }

    /// <summary>How much of the text's width its ancestors leave on screen, in the text's own pixels.</summary>
    private static double VisibleWidth(TextBlock text, double width, UIElement root)
    {
        Rect own = text.TransformToVisual(root).TransformBounds(new Rect(0, 0, width, text.ActualHeight));
        if (own.Width <= 0) return width;
        double left = own.Left, right = own.Right;
        for (DependencyObject? parent = VisualTreeHelper.GetParent(text); parent is not null; parent = VisualTreeHelper.GetParent(parent))
        {
            // A Canvas has no size of its own: its children are drawn outside it.
            if (parent is not FrameworkElement box || box is Canvas || box.ActualWidth <= 0) continue;
            Rect bounds = box.TransformToVisual(root).TransformBounds(new Rect(0, 0, box.ActualWidth, box.ActualHeight));
            left = Math.Max(left, bounds.Left);
            right = Math.Min(right, bounds.Right);
            if (ReferenceEquals(parent, root)) break;

            // A box wider than the space its own parent gave it is cut to that space, such as a centered row of links
            // wider than its grid column. The slot is in the parent's pixels.
            Rect slot = LayoutInformation.GetLayoutSlot(box);
            double given = Math.Max(0, slot.Width - box.Margin.Left - box.Margin.Right);
            if (box.ActualWidth > given + Tolerance && VisualTreeHelper.GetParent(box) is UIElement outer)
            {
                Rect space = outer.TransformToVisual(root).TransformBounds(new Rect(slot.X + box.Margin.Left, slot.Y, given, slot.Height));
                left = Math.Max(left, space.Left);
                right = Math.Min(right, space.Right);
            }
        }
        return Math.Max(0, right - left) * width / own.Width;
    }

    private static string? KeyOf(string shown)
    {
        if (s_keyOfText.TryGetValue(shown, out string? known)) return known;
        string trimmed = shown.Trim();
        string? key = null;
        foreach (var (k, pattern) in s_known)
        {
            if (pattern.IsMatch(trimmed)) { key = k; break; }
        }
        s_keyOfText[shown] = key;
        return key;
    }

    /// <summary>The control the text is in, such as "ComboBox DimensionStrategyComboBox", to find it on screen.</summary>
    private static string Where(DependencyObject element)
    {
        for (DependencyObject? e = element; e is not null; e = VisualTreeHelper.GetParent(e))
        {
            if (e is Control control) return $"{control.GetType().Name} {control.Name}".Trim();
        }
        return "";
    }

    private static string Px(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);
}
