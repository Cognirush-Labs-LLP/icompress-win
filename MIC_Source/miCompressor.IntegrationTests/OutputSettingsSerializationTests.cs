using miCompressor.core;
using System.Reflection;
using System.Text.Json;

namespace miCompressor.IntegrationTests;

/// <summary>
/// Saved settings go through System.Text.Json, as AppSettingsManager stores them. Every setting, including ones added later, must survive a save and load.
/// </summary>
public class OutputSettingsSerializationTests
{
    [Fact]
    public void EverySetting_SurvivesSaveAndLoad()
    {
        var saved = new OutputSettings();
        List<PropertyInfo> settings = typeof(OutputSettings).GetProperties().Where(p => p.CanRead && p.CanWrite).ToList();
        foreach (PropertyInfo p in settings)
            p.SetValue(saved, ChangedValue(p, p.GetValue(saved)));

        OutputSettings loaded = JsonSerializer.Deserialize<OutputSettings>(JsonSerializer.Serialize(saved))!;

        foreach (PropertyInfo p in settings)
            Assert.True(SameValue(p.GetValue(saved), p.GetValue(loaded)), $"{p.Name} was not restored");
    }

    private static object ChangedValue(PropertyInfo p, object? value) => value switch
    {
        bool b => !b,
        uint u => u + 1,
        int i => i + 1,
        double d => d + 1.5,
        string s => s + "x",
        Enum e => Enum.GetValues(p.PropertyType).Cast<object>().First(v => !v.Equals(e)),
        PrintDimension => new PrintDimension("Custom", 10, 7, 0.2),
        _ => throw new NotSupportedException($"Add a changed value for {p.Name} ({p.PropertyType.Name})"),
    };

    private static bool SameValue(object? a, object? b) => a is PrintDimension x && b is PrintDimension y
        ? x.CommonName == y.CommonName && x.LongEdgeInInch == y.LongEdgeInInch && x.ShortEdgeInInch == y.ShortEdgeInInch && x.Margin == y.Margin
        : Equals(a, b);
}
