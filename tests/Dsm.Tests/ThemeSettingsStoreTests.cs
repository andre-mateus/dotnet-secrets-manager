using Dsm.Themes;

namespace Dsm.Tests;

public sealed class ThemeSettingsStoreTests : IDisposable
{
    readonly string _dir = Path.Combine(Path.GetTempPath(), "dsm-store-" + Guid.NewGuid().ToString("N"));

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

    ThemeSettingsStore Store(string json = "{}", string active = "terminal")
    {
        var path = Write(json);
        return new ThemeSettingsStore(path, SettingsFile.Load(path), active);
    }

    [Fact]
    public void Names_AreTheBuiltInThemes_ThenTheCustomOnes()
    {
        var store = Store("""{"themes":{"mine":{"extends":"mocha"}}}""");
        Assert.Equal([.. ThemeCatalog.Names, "mine"], store.Names);
    }

    [Fact]
    public void ItReportsWhatIsInUse()
    {
        var store = Store("""{"background":"theme"}""", active: "mocha");
        Assert.Equal(FilePath, store.Path);
        Assert.Equal("mocha", store.ActiveTheme);
        Assert.Equal(BackgroundMode.Theme, store.Background);
    }

    [Fact]
    public void Save_WritesTheChoice_KeepingCommentsAndTheBackgroundSetting()
    {
        var store = Store("{\n  // keep me\n  \"background\": \"theme\"\n}");
        store.Save("latte");

        Assert.Contains("// keep me", File.ReadAllText(FilePath));
        var reloaded = SettingsFile.Load(FilePath);
        Assert.Equal("latte", reloaded.Theme);
        Assert.Equal(BackgroundMode.Theme, reloaded.Background);
    }

    [Fact]
    public void Save_ACustomTheme_Works()
    {
        var store = Store("""{"themes":{"mine":{"extends":"mocha"}}}""");
        store.Save("mine");
        Assert.Equal("mine", SettingsFile.Load(FilePath).Theme);
    }

    [Fact]
    public void Save_CreatesTheFile_WhenThereIsNone()
    {
        var store = new ThemeSettingsStore(FilePath, ThemeSettings.Defaults, "terminal");
        store.Save("mocha");
        Assert.Equal("mocha", SettingsFile.Load(FilePath).Theme);
    }

    [Fact]
    public void Save_AnUnknownTheme_IsRefused_AndWritesNothing()
    {
        var store = Store("""{"theme":"mocha"}""");
        var before = File.ReadAllText(FilePath);
        Assert.Throws<ArgumentException>(() => store.Save("nope"));
        Assert.Equal(before, File.ReadAllText(FilePath));
    }

    [Fact]
    public void Save_NeverOverwritesABrokenFile()
    {
        var path = Write("{ not json");
        var store = new ThemeSettingsStore(path, SettingsFile.Load(path), "terminal");
        Assert.Throws<InvalidDataException>(() => store.Save("mocha"));
        Assert.Equal("{ not json", File.ReadAllText(path));
    }
}
