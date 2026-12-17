using miCompressor.core;
using System;
using System.IO;

namespace miCompressor.IntegrationTests;

public class SendToShortcutTests : IDisposable
{
    private readonly string dir = Directory.CreateTempSubdirectory("mic-sendto-").FullName;
    private string Shortcut => Path.Combine(dir, "Mass Image Compressor.lnk");

    public void Dispose() => Directory.Delete(dir, recursive: true);

    private string CreateExe(string folder)
    {
        string path = Path.Combine(Directory.CreateDirectory(Path.Combine(dir, folder)).FullName, "app.exe");
        File.WriteAllText(path, "");
        return path;
    }

    [Fact]
    public void WorkingShortcutIsKept()
    {
        SendToIntegration.AddOrRepairShortcut(Shortcut, CreateExe("4.3.0"));
        byte[] original = File.ReadAllBytes(Shortcut);

        SendToIntegration.AddOrRepairShortcut(Shortcut, CreateExe("4.3.1"));

        Assert.Equal(original, File.ReadAllBytes(Shortcut));
    }

    [Theory]
    [InlineData("")]
    [InlineData(@"C:\missing folder\a.jpg")]
    [InlineData("a|b?.jpg")]
    public void PathThatCannotBeOpenedIsRefused(string path) =>
        Assert.Equal(PathAddedResult.InvalidPath, new FileStore().Enqueue(path));

    [Fact]
    public void ShortcutToMissingExeIsReplaced()
    {
        string oldExe = CreateExe("4.3.0");
        SendToIntegration.AddOrRepairShortcut(Shortcut, oldExe);
        File.Delete(oldExe);

        string newExe = CreateExe("4.3.1");
        SendToIntegration.AddOrRepairShortcut(Shortcut, newExe);
        byte[] repaired = File.ReadAllBytes(Shortcut);

        // Kept from now on only if it really points to the new exe, the only one that exists.
        SendToIntegration.AddOrRepairShortcut(Shortcut, CreateExe("4.3.2"));
        Assert.Equal(repaired, File.ReadAllBytes(Shortcut));
    }
}
