using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

namespace miCompressor.core;

public static partial class SendToIntegration
{
    public static readonly string ShortcutPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                                                              "Microsoft\\Windows\\SendTo", "Mass Image Compressor.lnk");

    /// <summary>
    /// Add Shortcut to "Send To" list (folder) for current user. A shortcut that still works isn't changed, even if it opens another copy of MIC.
    /// One whose target is gone is replaced: each Microsoft Store update moves the app to a new folder.
    /// </summary>
    public static void AddToSendTo()
    {
        try
        {
            string exePath = Environment.ProcessPath;

            // Ensure MIC's executable exists before proceeding
            if (!File.Exists(exePath))
                return;

            AddOrRepairShortcut(ShortcutPath, exePath);
        }
        catch
        {
            //Ignore. Access right or some other issue. User can do this manually. 
        }
    }

    /// <summary>
    /// Remove entry from "Send To" menu. 
    /// </summary>
    /// <returns></returns>
    public static bool RemoveFromSendTo()
    {
        try
        {
            if (File.Exists(ShortcutPath))
                File.Delete(ShortcutPath);
        }
        catch
        {
            return false;
        }
        return true;
    }


    /// <summary>
    /// Writes the .lnk unless it already exists and its target does too.
    /// Uses the Windows ShellLink COM object. Typed COM interfaces, because native AOT has no late-bound COM (dynamic, WScript.Shell).
    /// </summary>
    internal static unsafe void AddOrRepairShortcut(string shortcutPath, string targetPath)
    {
        Guid shellLinkClass = new("00021401-0000-0000-C000-000000000046");
        Guid iid = typeof(IShellLinkW).GUID;
        Marshal.ThrowExceptionForHR(CoCreateInstance(in shellLinkClass, 0, 1 /* CLSCTX_INPROC_SERVER */, in iid, out nint pointer));
        try
        {
            object link = new StrategyBasedComWrappers().GetOrCreateObjectForComInstance(pointer, CreateObjectFlags.None);
            var shellLink = (IShellLinkW)link;

            if (File.Exists(shortcutPath))
            {
                ((IPersistFile)link).Load(shortcutPath, 0);
                char* currentTarget = stackalloc char[1024];
                shellLink.GetPath(currentTarget, 1024, 0, 0);
                if (File.Exists(new string(currentTarget))) return;
            }

            shellLink.SetPath(targetPath);
            shellLink.SetDescription("Mass Image Compressor");
            shellLink.SetWorkingDirectory(Path.GetDirectoryName(targetPath)!);
            shellLink.SetIconLocation(targetPath, 0);
            ((IPersistFile)link).Save(shortcutPath, 1);
        }
        finally
        {
            Marshal.Release(pointer);
        }
    }

    [LibraryImport("ole32.dll")]
    private static partial int CoCreateInstance(in Guid classId, nint outer, uint context, in Guid interfaceId, out nint result);
}

// Methods are listed in native vtable order; the *Slot ones are never called and only hold their place.
[GeneratedComInterface(StringMarshalling = StringMarshalling.Utf16)]
[Guid("000214F9-0000-0000-C000-000000000046")]
internal unsafe partial interface IShellLinkW
{
    void GetPath(char* file, int length, nint findData, uint flags);
    void GetIDListSlot(); void SetIDListSlot(); void GetDescriptionSlot();
    void SetDescription(string description);
    void GetWorkingDirectorySlot();
    void SetWorkingDirectory(string directory);
    void GetArgumentsSlot(); void SetArgumentsSlot(); void GetHotkeySlot(); void SetHotkeySlot(); void GetShowCmdSlot(); void SetShowCmdSlot(); void GetIconLocationSlot();
    void SetIconLocation(string path, int index);
    void SetRelativePathSlot(); void ResolveSlot();
    void SetPath(string path);
}

[GeneratedComInterface(StringMarshalling = StringMarshalling.Utf16)]
[Guid("0000010B-0000-0000-C000-000000000046")]
internal partial interface IPersistFile
{
    void GetClassIDSlot(); void IsDirtySlot();
    void Load(string fileName, uint mode);
    void Save(string fileName, int remember);
}
