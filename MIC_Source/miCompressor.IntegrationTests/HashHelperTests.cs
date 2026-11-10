using miCompressor.core;
using miCompressor.core.common;
using System.Text.Json;

namespace miCompressor.IntegrationTests;

/// <summary>
/// HashHelper hashed enums through JSON before native AOT; it now writes their number. The text, and so the hash, must not change.
/// </summary>
public class HashHelperTests
{
    [Fact]
    public void Enums_HashAsTheirJsonText()
    {
        foreach (Enum e in Enum.GetValues<OutputFormat>().Cast<Enum>().Concat(Enum.GetValues<DimensionReductionStrategy>().Cast<Enum>()))
        {
            Assert.Equal(JsonSerializer.Serialize(e, e.GetType()), Convert.ToInt64(e).ToString());
            Assert.Equal(HashHelper.ComputeStableHash(Convert.ToInt64(e)), HashHelper.ComputeStableHash(e));
        }
    }
}
