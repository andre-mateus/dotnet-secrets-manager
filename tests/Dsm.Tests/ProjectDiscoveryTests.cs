using Dsm.Core;

namespace Dsm.Tests;

public class ProjectDiscoveryTests
{
    static string Tmp()
    {
        var d = Path.Combine(Path.GetTempPath(), "dsm-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(d);
        return d;
    }

    static string Proj(string dir, string name, string body = "<PropertyGroup/>")
    {
        var p = Path.Combine(dir, name, name + ".csproj");
        Directory.CreateDirectory(Path.GetDirectoryName(p)!);
        File.WriteAllText(p, $"<Project Sdk=\"Microsoft.NET.Sdk\">{body}</Project>");
        return p;
    }

    [Fact]
    public void Sln_MissingProject_WarnsAndSkips()
    {
        var d = Tmp();
        Proj(d, "A", "<PropertyGroup><UserSecretsId>abc</UserSecretsId></PropertyGroup>");
        File.WriteAllText(Path.Combine(d, "x.sln"),
            "Project(\"{FAE04EC0}\") = \"A\", \"A\\A.csproj\", \"{1}\"\nEndProject\n" +
            "Project(\"{FAE04EC0}\") = \"B\", \"B\\B.csproj\", \"{2}\"\nEndProject\n");
        var (projects, warnings) = ProjectDiscovery.Discover(d);
        Assert.Single(projects);
        Assert.Equal("abc", projects[0].UserSecretsId);
        Assert.Single(warnings);
    }

    [Fact]
    public void Slnx_Parsed()
    {
        var d = Tmp();
        Proj(d, "A");
        File.WriteAllText(Path.Combine(d, "x.slnx"), "<Solution><Project Path=\"A/A.csproj\" /></Solution>");
        var (projects, warnings) = ProjectDiscovery.Discover(d);
        Assert.Single(projects);
        Assert.Empty(warnings);
        Assert.Null(projects[0].UserSecretsId);
    }

    [Fact]
    public void NoSln_ScansCsproj()
    {
        var d = Tmp();
        Proj(d, "A");
        Proj(d, "B");
        Assert.Equal(2, ProjectDiscovery.Discover(d).Projects.Count);
    }

    [Fact]
    public void SetUserSecretsId_AddsOnce_ThenThrows()
    {
        var p = Proj(Tmp(), "A");
        ProjectDiscovery.SetUserSecretsId(p, "id1");
        Assert.Contains("<UserSecretsId>id1</UserSecretsId>", File.ReadAllText(p));
        Assert.Throws<InvalidOperationException>(() => ProjectDiscovery.SetUserSecretsId(p, "id2"));
    }

    [Fact]
    public void SetUserSecretsId_NoPropertyGroup_CreatesOne()
    {
        var p = Proj(Tmp(), "A", "");
        ProjectDiscovery.SetUserSecretsId(p, "id1");
        Assert.Contains("<UserSecretsId>id1</UserSecretsId>", File.ReadAllText(p));
    }
}
