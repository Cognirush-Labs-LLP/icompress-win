using System.Text.Json;
using System.Text.Json.Serialization;

namespace miCompressor.core;

/// <summary>
/// JSON code generated at compile time for every type that settings storage turns into JSON.
/// Native AOT has no reflection-based JSON: a type missing here fails to save or load, and settings storage hides that failure.
/// </summary>
[JsonSerializable(typeof(OutputSettings))]
[JsonSerializable(typeof(string))]
[JsonSerializable(typeof(int))]
[JsonSerializable(typeof(bool))]
[JsonSerializable(typeof(double))]
internal partial class SettingsJsonContext : JsonSerializerContext
{
    public static string Serialize<T>(T value) => JsonSerializer.Serialize(value, typeof(T), Default);

    public static T? Deserialize<T>(string json) => (T?)JsonSerializer.Deserialize(json, typeof(T), Default);
}
