using Dsm.Core;

namespace Dsm.Tests;

public class PrivateFileTests : IDisposable
{
    readonly string _dir = Directory.CreateTempSubdirectory("dsm-private-").FullName;

    public void Dispose() => Directory.Delete(_dir, recursive: true);

    [Fact]
    public void WritesTheText_WithoutAByteOrderMark()
    {
        var path = Path.Combine(_dir, "a.env");
        PrivateFile.WriteAllText(path, "A=\"1\"\n");
        Assert.Equal([(byte)'A', (byte)'=', (byte)'"', (byte)'1', (byte)'"', (byte)'\n'], File.ReadAllBytes(path));
    }

    [Fact]
    public void ANewFile_IsReadableByItsOwnerOnly()
    {
        if (OperatingSystem.IsWindows()) return; // no Unix permissions there
        var path = Path.Combine(_dir, "new.env");
        PrivateFile.WriteAllText(path, "x");
        Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(path));
    }

    [Fact]
    public void AnExistingWorldReadableFile_IsTightenedWhenReplaced()
    {
        if (OperatingSystem.IsWindows()) return;
        var path = Path.Combine(_dir, "old.env");
        File.WriteAllText(path, "old");
        File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead | UnixFileMode.OtherRead);

        PrivateFile.WriteAllText(path, "new");

        Assert.Equal("new", File.ReadAllText(path));
        Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(path));
    }
}
