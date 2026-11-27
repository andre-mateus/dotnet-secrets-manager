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

    // ---- the edit is one small insertion: nothing else in the file changes ------------------------------

    static string RawProj(string text, bool bom = false, string name = "A")
    {
        var p = Path.Combine(Tmp(), name + ".csproj");
        File.WriteAllText(p, text, new System.Text.UTF8Encoding(bom));
        return p;
    }

    [Fact]
    public void SetUserSecretsId_KeepsTheLayout_AddsNoXmlDeclarationOrBom()
    {
        var p = RawProj("<Project Sdk=\"Microsoft.NET.Sdk.Web\">\n\n  <PropertyGroup>\n    <TargetFramework>net11.0</TargetFramework>\n    <Nullable>enable</Nullable>\n  </PropertyGroup>\n\n</Project>\n");
        ProjectDiscovery.SetUserSecretsId(p, "id1");

        Assert.Equal("<Project Sdk=\"Microsoft.NET.Sdk.Web\">\n\n  <PropertyGroup>\n    <TargetFramework>net11.0</TargetFramework>\n    <Nullable>enable</Nullable>\n    <UserSecretsId>id1</UserSecretsId>\n  </PropertyGroup>\n\n</Project>\n",
            File.ReadAllText(p));
        Assert.NotEqual(0xEF, File.ReadAllBytes(p)[0]); // no byte-order mark was added
    }

    [Fact]
    public void SetUserSecretsId_KeepsWindowsLineEndings()
    {
        var p = RawProj("<Project>\r\n  <PropertyGroup>\r\n    <A>1</A>\r\n  </PropertyGroup>\r\n</Project>\r\n");
        ProjectDiscovery.SetUserSecretsId(p, "id1");
        Assert.Equal("<Project>\r\n  <PropertyGroup>\r\n    <A>1</A>\r\n    <UserSecretsId>id1</UserSecretsId>\r\n  </PropertyGroup>\r\n</Project>\r\n", File.ReadAllText(p));
    }

    [Fact]
    public void SetUserSecretsId_KeepsAByteOrderMarkThatWasThere()
    {
        var p = RawProj("<Project>\n  <PropertyGroup>\n    <A>1</A>\n  </PropertyGroup>\n</Project>\n", bom: true);
        ProjectDiscovery.SetUserSecretsId(p, "id1");
        Assert.Equal([0xEF, 0xBB, 0xBF], File.ReadAllBytes(p)[..3]);
        Assert.Equal(1, File.ReadAllText(p).Split("<UserSecretsId>").Length - 1);
    }

    [Fact]
    public void SetUserSecretsId_EmptyAndSelfClosedGroups_GetOneIndentedLine()
    {
        var empty = RawProj("<Project>\n  <PropertyGroup>\n  </PropertyGroup>\n</Project>\n");
        ProjectDiscovery.SetUserSecretsId(empty, "id1");
        Assert.Equal("<Project>\n  <PropertyGroup>\n    <UserSecretsId>id1</UserSecretsId>\n  </PropertyGroup>\n</Project>\n", File.ReadAllText(empty));

        var selfClosed = RawProj("<Project>\n  <PropertyGroup />\n</Project>\n");
        ProjectDiscovery.SetUserSecretsId(selfClosed, "id1");
        Assert.Equal("<Project>\n  <PropertyGroup>\n    <UserSecretsId>id1</UserSecretsId>\n  </PropertyGroup>\n</Project>\n", File.ReadAllText(selfClosed));
    }

    [Fact]
    public void SetUserSecretsId_SkipsAConditionalGroup_AndAddsAPropertyGroupWhenThereIsNoPlainOne()
    {
        var p = RawProj("<Project>\n  <PropertyGroup Condition=\"'$(X)' == '1'\">\n    <A>1</A>\n  </PropertyGroup>\n</Project>\n");
        ProjectDiscovery.SetUserSecretsId(p, "id1");
        Assert.Equal("<Project>\n  <PropertyGroup>\n    <UserSecretsId>id1</UserSecretsId>\n  </PropertyGroup>\n  <PropertyGroup Condition=\"'$(X)' == '1'\">\n    <A>1</A>\n  </PropertyGroup>\n</Project>\n", File.ReadAllText(p));
    }

    [Fact]
    public void SetUserSecretsId_Utf16File_IsRefusedUntouched()
    {
        var p = Path.Combine(Tmp(), "A.csproj");
        File.WriteAllText(p, "<Project><PropertyGroup/></Project>", System.Text.Encoding.Unicode);
        var before = File.ReadAllBytes(p);
        Assert.Throws<InvalidDataException>(() => ProjectDiscovery.SetUserSecretsId(p, "id1"));
        Assert.Equal(before, File.ReadAllBytes(p));
    }
}
