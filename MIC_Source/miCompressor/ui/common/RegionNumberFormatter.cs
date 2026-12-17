using System;
using System.Globalization;
using System.Linq;
using Windows.Globalization.NumberFormatting;

namespace miCompressor.ui;

/// <summary>
/// Number format of every NumberBox: shows numbers the way the Windows region writes them, and reads both "66.66" and "66,66" in every region.
/// WinUI's own format reads "66.66" as 6666 on a German PC, which a percentage box then silently turns into 100.
/// </summary>
public sealed partial class RegionNumberFormatter : INumberFormatter2, INumberParser
{
    /// <summary>For percentages and inches, which never reach a thousand: "66.666" has three decimals.</summary>
    public static RegionNumberFormatter Decimals { get; } = new(allowThousands: false);

    /// <summary>For pixels and file sizes: "1.920" is 1920 on a German PC and "1,920" on an English one.</summary>
    public static RegionNumberFormatter Thousands { get; } = new(allowThousands: true);

    private readonly bool _allowThousands;

    private RegionNumberFormatter(bool allowThousands) => _allowThousands = allowThousands;

    public string FormatDouble(double value) => value.ToString("0.######", CultureInfo.CurrentCulture);
    public string FormatInt(long value) => value.ToString(CultureInfo.CurrentCulture);
    public string FormatUInt(ulong value) => value.ToString(CultureInfo.CurrentCulture);

    public long? ParseInt(string text) => (long?)ParseDouble(text);
    public ulong? ParseUInt(string text) => (ulong?)ParseDouble(text);

    /// <returns>Null if the text isn't a number, which makes the NumberBox go back to its last value.</returns>
    public double? ParseDouble(string text)
    {
        text = string.Concat(text.Where(c => !char.IsWhiteSpace(c))); // French and Russian group thousands with spaces
        int last = text.LastIndexOfAny(['.', ',']);
        if (last >= 0)
        {
            char separator = text[last];
            string whole = text[..last], rest = text[(last + 1)..];
            bool groupsThousands = whole.Contains(separator)
                || (_allowThousands && rest.Length == 3 && separator.ToString() != CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator);
            text = whole.Replace(".", "").Replace(",", "") + (groupsThousands ? "" : ".") + rest;
        }
        return double.TryParse(text, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out double value) ? value : null;
    }
}
