using System;
using System.IO;
using System.Text;

namespace miCompressor.core;

/// <summary>
/// Runs tools that only understand file names in the PC's own code page (gifsicle, gif2apng, apngopt). Any other name reaches them as "????",
/// such as a Russian file name on a German PC.
/// </summary>
internal static class PlainFileNames
{
    /// <summary>
    /// Runs the tool on the given files. If a path has anything but English characters, the tool works on copies with plain names.
    /// </summary>
    /// <param name="output">Same as <paramref name="input"/> if the tool changes the file in place.</param>
    /// <param name="arguments">Builds the tool's arguments from the input and output path to use.</param>
    public static int Execute(ProcessExecutor tool, string input, string output, Func<string, string, string> arguments)
    {
        if (Ascii.IsValid(input) && Ascii.IsValid(output))
            return tool.Execute(arguments(input, output));

        // The tool runs inside the folder and gets names without a path, as the temp folder's path can hold the Windows user's name.
        string dir = TempDataManager.CreateTempDir();
        try
        {
            string plainInput = "input" + Path.GetExtension(input);
            string plainOutput = output == input ? plainInput : "output" + Path.GetExtension(output);
            string inputCopy = Path.Combine(dir, plainInput);
            File.Copy(input, inputCopy);
            File.SetAttributes(inputCopy, FileAttributes.Normal); // a copy of a read-only file is read-only too

            int exitCode = tool.Execute(arguments(plainInput, plainOutput), workingDirectory: dir);

            string result = Path.Combine(dir, plainOutput);
            if (File.Exists(result))
                File.Copy(result, output, overwrite: true);
            return exitCode;
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }
}
