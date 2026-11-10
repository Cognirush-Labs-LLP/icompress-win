using miCompressor.core;
using System.Reflection;
using System.Text.Json;

namespace miCompressor.IntegrationTests;

/// <summary>
/// Saved settings go through SettingsJsonContext (compile-time JSON code, needed by native AOT). Every setting, including ones added later,
/// must survive a save and load, and the JSON must match what the reflection-based serializer wrote, so settings saved by older versions still load.
/// </summary>
public class OutputSettingsSerializationTests
{
    [Fact]
    public void EverySetting_SurvivesSaveAndLoad()
    {
        OutputSettings saved = WithEverySettingChanged(out List<PropertyInfo> settings);

        OutputSettings loaded = SettingsJsonContext.Deserialize<OutputSettings>(SettingsJsonContext.Serialize(saved))!;

        foreach (PropertyInfo p in settings)
            Assert.True(SameValue(p.GetValue(saved), p.GetValue(loaded)), $"{p.Name} was not restored");
    }

    [Fact]
    public void Json_IsTheSameAsTheReflectionSerializer()
    {
        OutputSettings changed = WithEverySettingChanged(out _);

        Assert.Equal(JsonSerializer.Serialize(new OutputSettings()), SettingsJsonContext.Serialize(new OutputSettings()));
        Assert.Equal(JsonSerializer.Serialize(changed), SettingsJsonContext.Serialize(changed));
    }

    [Fact]
    public void SettingsFile_IsTheSameAsTheReflectionSerializer()
    {
        string type = typeof(OutputSettings).AssemblyQualifiedName!;
        foreach (object value in new object[] { "C:\\Pictures\\<\"quoted\"> ünïcode + 'x'", 42, -7, true, false, 1213.5, 0.1, 1e-7, 1920.0, SettingsJsonContext.Serialize(new OutputSettings()) })
            Assert.Equal(JsonSerializer.Serialize(new { Type = type, Value = value }), FileSettingsStorage.ToFileJson(type, value));
    }

    private static OutputSettings WithEverySettingChanged(out List<PropertyInfo> settings)
    {
        var s = new OutputSettings();
        settings = typeof(OutputSettings).GetProperties().Where(p => p.CanRead && p.CanWrite).ToList();
        foreach (PropertyInfo p in settings)
            p.SetValue(s, ChangedValue(p, p.GetValue(s)));
        return s;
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
