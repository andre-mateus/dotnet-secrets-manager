using System.Text;

namespace Dsm.Core;

/// <summary>Writes a file that holds secrets in plain text so that only its owner can read it (where the system has Unix permissions).</summary>
public static class PrivateFile
{
    /// <summary>
    /// Create or replace <paramref name="path"/> with UTF-8 text (no byte-order mark). On macOS and Linux the file ends up
    /// readable and writable by its owner only, also when it already existed with looser permissions.
    /// </summary>
    public static void WriteAllText(string path, string text)
    {
        var options = new FileStreamOptions { Mode = FileMode.Create, Access = FileAccess.Write };
        if (!OperatingSystem.IsWindows()) options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        using (var stream = new FileStream(path, options))
        using (var writer = new StreamWriter(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false)))
            writer.Write(text);

        // UnixCreateMode only applies when the file is created; an existing file keeps its old permissions.
        if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite);
    }
}
