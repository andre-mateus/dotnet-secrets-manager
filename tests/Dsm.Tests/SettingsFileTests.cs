using System.Text.Json.Nodes;
using Dsm.Core;
using Dsm.Themes;

namespace Dsm.Tests;

public sealed class SettingsFileTests : IDisposable
{
    readonly string _dir = Path.Combine(Path.GetTempPath(), "dsm-settings-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        try { Directory.Delete(_dir, true); } catch (IOException) { }
    }

    string FilePath => Path.Combine(_dir, "dsm", "settings.json");

    string Write(string json)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath, json);
        return FilePath;
    }

    // ---- where the file lives -------------------------------------------------------------------------

    [Fact]
    public void MacAndLinux_UseXdgConfigHome_ElseDotConfig()
    {
        Assert.Equal(Path.Combine("xdg", "dsm", "settings.json"), SettingsFile.PathFor(false, "xdg", "AppData", "home"));
        Assert.Equal(Path.Combine("home", ".config", "dsm", "settings.json"), SettingsFile.PathFor(false, null, "AppData", "home"));
        Assert.Equal(Path.Combine("home", ".config", "dsm", "settings.json"), SettingsFile.PathFor(false, "", "AppData", "home"));
    }

    [Fact]
    public void Windows_UsesAppData() =>
        Assert.Equal(Path.Combine("AppData", "dsm", "settings.json"), SettingsFile.PathFor(true, "xdg", "AppData", "home"));

    // ---- reading --------------------------------------------------------------------------------------

    [Fact]
    public void Load_MissingFile_IsTheDefaults_WithoutWarnings()
    {
        var s = SettingsFile.Load(FilePath);
        Assert.Null(s.Theme);
        Assert.Empty(s.Warnings);
    }

    [Fact]
    public void Load_ReadsTheFile()
    {
        var s = SettingsFile.Load(Write("""{"theme":"mocha","background":"theme"}"""));
        Assert.Equal("mocha", s.Theme);
        Assert.Equal(BackgroundMode.Theme, s.Background);
    }

    [Fact]
    public void Load_BrokenFile_IsAWarning_NotACrash()
    {
        var s = SettingsFile.Load(Write("{ not json"));
        Assert.Null(s.Theme);
        Assert.Single(s.Warnings);
    }

    // ---- saving ---------------------------------------------------------------------------------------

    [Fact]
    public void SaveTheme_CreatesTheFileAndItsFolder()
    {
        SettingsFile.SaveTheme(FilePath, "mocha");
        Assert.Equal("mocha", SettingsFile.Load(FilePath).Theme);
    }

    [Fact]
    public void SaveTheme_KeepsCommentsAndEverythingElse()
    {
        Write("""
            {
              // my colours
              "theme": "latte",
              "background": "theme", // solid, please
              "themes": { "mine": { "extends": "mocha" } }
            }
            """.ReplaceLineEndings("\n"));

        SettingsFile.SaveTheme(FilePath, "mine");

        var text = File.ReadAllText(FilePath);
        Assert.Contains("// my colours", text);
        Assert.Contains("// solid, please", text);
        var s = SettingsFile.Load(FilePath);
        Assert.Equal("mine", s.Theme);
        Assert.Equal(BackgroundMode.Theme, s.Background);
        Assert.Contains("mine", s.CustomThemes.Keys);
        Assert.Empty(s.Warnings);
    }

    [Fact]
    public void SaveTheme_AddsTheKey_WhenTheFileHasNoTheme()
    {
        Write("""{"background":"theme"}""");
        SettingsFile.SaveTheme(FilePath, "frappe");
        var s = SettingsFile.Load(FilePath);
        Assert.Equal("frappe", s.Theme);
        Assert.Equal(BackgroundMode.Theme, s.Background);
    }

    [Fact]
    public void SaveTheme_NeverOverwritesABrokenFile()
    {
        Write("{ not json");
        Assert.Throws<InvalidDataException>(() => SettingsFile.SaveTheme(FilePath, "mocha"));
        Assert.Equal("{ not json", File.ReadAllText(FilePath));
    }

    [Fact]
    public void SaveTheme_WritesValidJson()
    {
        SettingsFile.SaveTheme(FilePath, "a \"quoted\" name");
        Assert.Equal("a \"quoted\" name", (string?)JsonNode.Parse(File.ReadAllText(FilePath))!["theme"]);
    }
}
