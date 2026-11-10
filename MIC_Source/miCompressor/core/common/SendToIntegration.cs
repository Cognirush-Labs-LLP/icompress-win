using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

namespace miCompressor.core;

public static partial class SendToIntegration
{

    /// <summary>
    /// Add Shortcut to "Send To" list (folder) for current user. If shortcut already exists with same name, we don't change anything. 
    /// </summary>
    public static void AddToSendTo()
    {
        try
        {
            string sendToPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                                             "Microsoft\\Windows\\SendTo");
            string shortcutPath = Path.Combine(sendToPath, "Mass Image Compressor.lnk");

            if (File.Exists(shortcutPath)) return; // Prevent duplicate shortcut

            string exePath = Environment.ProcessPath;

            // Ensure MIC's executable exists before proceeding
            if (!File.Exists(exePath))
                return;

            CreateShortcut(shortcutPath, exePath, "Mass Image Compressor");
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
            string shortcutPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                                               "Microsoft\\Windows\\SendTo", "Mass Image Compressor.lnk");

            if (File.Exists(shortcutPath))
                File.Delete(shortcutPath);
        }
        catch
        {
            return false;
        }
        return true;
    }


    /// <summary>
    /// Creates the .lnk through the Windows ShellLink COM object. Typed COM interfaces, because native AOT has no late-bound COM (dynamic, WScript.Shell).
    /// </summary>
    private static void CreateShortcut(string shortcutPath, string targetPath, string description)
    {
        Guid shellLinkClass = new("00021401-0000-0000-C000-000000000046");
        Guid iid = typeof(IShellLinkW).GUID;
        Marshal.ThrowExceptionForHR(CoCreateInstance(in shellLinkClass, 0, 1 /* CLSCTX_INPROC_SERVER */, in iid, out nint pointer));
        try
        {
            object link = new StrategyBasedComWrappers().GetOrCreateObjectForComInstance(pointer, CreateObjectFlags.None);
            var shellLink = (IShellLinkW)link;
            shellLink.SetPath(targetPath);
            shellLink.SetDescription(description);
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
internal partial interface IShellLinkW
{
    void GetPathSlot(); void GetIDListSlot(); void SetIDListSlot(); void GetDescriptionSlot();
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
    void GetClassIDSlot(); void IsDirtySlot(); void LoadSlot();
    void Save(string fileName, int remember);
}
