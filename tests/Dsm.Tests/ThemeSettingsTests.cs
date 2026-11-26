using Dsm.Themes;

namespace Dsm.Tests;

public class ThemeSettingsTests
{
    const string Mine = """{"themes":{"mine":{"extends":"mocha","colors":{"accent":"#112233"}}}}""";

    static readonly string AllNine =
        """{"background":"#000001","text":"#000002","subtle":"#000003","muted":"#000004","field":"#000005","accent":"#000006","selection":"#000007","hotkey":"#000008","error":"#000009"}""";

    // ---- reading the file -----------------------------------------------------------------------------

    [Fact]
    public void EmptyObject_IsTheDefaults_WithoutWarnings()
    {
        var s = ThemeSettings.Parse("{}");
        Assert.Null(s.Theme);
        Assert.Equal(BackgroundMode.Terminal, s.Background);
        Assert.Empty(s.CustomThemes);
        Assert.Empty(s.Warnings);
        Assert.Empty(ThemeSettings.Parse("  ").Warnings);
    }

    [Fact]
    public void ThemeAndBackground_AreRead_CaseInsensitively()
    {
        var s = ThemeSettings.Parse("""{"theme":"mocha","background":"Theme"}""");
        Assert.Equal("mocha", s.Theme);
        Assert.Equal(BackgroundMode.Theme, s.Background);
        Assert.Empty(s.Warnings);
        Assert.Equal(BackgroundMode.Terminal, ThemeSettings.Parse("""{"background":"terminal"}""").Background);
    }

    [Fact]
    public void CommentsTrailingCommasAndUnknownKeys_AreFine()
    {
        var s = ThemeSettings.Parse("{\n  // my theme\n  \"theme\": \"latte\", /* note */\n  \"somethingNew\": 1,\n}");
        Assert.Equal("latte", s.Theme);
        Assert.Empty(s.Warnings);
    }

    [Fact]
    public void WrongValues_WarnAndFallBack_NeverThrow()
    {
        var s = ThemeSettings.Parse("""{"theme":5,"background":"purple"}""");
        Assert.Null(s.Theme);
        Assert.Equal(BackgroundMode.Terminal, s.Background);
        Assert.Equal(2, s.Warnings.Count);
        Assert.Contains(s.Warnings, w => w.Contains("\"theme\""));
        Assert.Contains(s.Warnings, w => w.Contains("\"background\""));
    }

    [Theory]
    [InlineData("{ not json")]
    [InlineData("[1,2]")]
    [InlineData("\"text\"")]
    public void BrokenFile_IsTheDefaults_WithOneWarning(string json)
    {
        var s = ThemeSettings.Parse(json);
        Assert.Null(s.Theme);
        Assert.Equal(BackgroundMode.Terminal, s.Background);
        Assert.Single(s.Warnings);
    }

    // ---- custom themes --------------------------------------------------------------------------------

    [Fact]
    public void CustomTheme_Extends_ABuiltIn_AndOverridesOnlyWhatItNames()
    {
        var s = ThemeSettings.Parse(Mine);
        Assert.Empty(s.Warnings);
        var mine = s.CustomThemes["mine"];
        Assert.Equal("mine", mine.Name);
        Assert.Equal(0x112233, mine.Colors.Accent);
        Assert.Equal(ThemeCatalog.Mocha.Colors with { Accent = 0x112233 }, mine.Colors);
        Assert.True(mine.Dark);
    }

    [Fact]
    public void CustomTheme_ExtendingALightFlavour_IsLight() =>
        Assert.False(ThemeSettings.Parse("""{"themes":{"day":{"extends":"latte"}}}""").CustomThemes["day"].Dark);

    [Fact]
    public void CustomTheme_CanExtendAnyPaletteTheme_NotJustCatppuccin()
    {
        var s = ThemeSettings.Parse("""{"themes":{"mine":{"extends":"dracula","colors":{"accent":"#112233"}}}}""");
        Assert.Empty(s.Warnings);
        Assert.Equal(ThemeCatalog.Dracula.Colors with { Accent = 0x112233 }, s.CustomThemes["mine"].Colors);
    }

    [Fact]
    public void CustomTheme_WithAllNineColours_NeedsNoBase_AndTheHashIsOptional()
    {
        var s = ThemeSettings.Parse("{\"themes\":{\"full\":{\"colors\":" + AllNine.Replace("#000005", "000005") + "}}}");
        Assert.Empty(s.Warnings);
        Assert.Equal(new ThemePalette(1, 2, 3, 4, 5, 6, 7, 8, 9), s.CustomThemes["full"].Colors);
    }

    [Fact]
    public void CustomTheme_MissingColours_IsIgnored_AndSaysWhich()
    {
        var s = ThemeSettings.Parse("""{"themes":{"half":{"colors":{"accent":"#112233"}}}}""");
        Assert.Empty(s.CustomThemes);
        var warning = Assert.Single(s.Warnings);
        Assert.Contains("themes.half", warning);
        Assert.Contains("background", warning);
        Assert.Contains("extends", warning);
    }

    [Fact]
    public void CustomTheme_BadHex_NamesTheExactKey_AndIsIgnored()
    {
        var s = ThemeSettings.Parse("""{"themes":{"mine":{"extends":"mocha","colors":{"accent":"#12"}}}}""");
        Assert.Empty(s.CustomThemes);
        var warning = Assert.Single(s.Warnings);
        Assert.Contains("themes.mine.colors.accent", warning);
        Assert.Contains("#12", warning);
    }

    [Fact]
    public void CustomTheme_UnknownColourName_IsIgnoredButTheThemeKept()
    {
        var s = ThemeSettings.Parse("""{"themes":{"mine":{"extends":"mocha","colors":{"sparkle":"#112233"}}}}""");
        Assert.Contains("mine", s.CustomThemes.Keys);
        Assert.Contains(s.Warnings, w => w.Contains("themes.mine.colors.sparkle"));
        Assert.Equal(ThemeCatalog.Mocha.Colors, s.CustomThemes["mine"].Colors);
    }

    [Theory]
    [InlineData("""{"themes":{"mine":{"extends":"nope"}}}""", "themes.mine.extends")]
    [InlineData("""{"themes":{"mocha":{"extends":"latte"}}}""", "themes.mocha")] // a built-in name
    [InlineData("""{"themes":{"terminal":{"extends":"latte"}}}""", "themes.terminal")]
    [InlineData("""{"themes":{"mine":5}}""", "themes.mine")]
    [InlineData("""{"themes":{"mine":{"extends":"mocha","colors":5}}}""", "themes.mine.colors")]
    [InlineData("""{"themes":[1]}""", "\"themes\"")]
    public void CustomTheme_Problems_AreWarnings_NotCrashes(string json, string mentions)
    {
        var s = ThemeSettings.Parse(json);
        Assert.Empty(s.CustomThemes);
        Assert.Contains(s.Warnings, w => w.Contains(mentions));
    }

    [Fact]
    public void OneBadCustomTheme_DoesNotSpoilTheOthers()
    {
        var s = ThemeSettings.Parse("""{"themes":{"bad":{"extends":"nope"},"good":{"extends":"frappe"}}}""");
        Assert.Equal(["good"], s.CustomThemes.Keys);
        Assert.Single(s.Warnings);
    }

    // ---- which theme is used --------------------------------------------------------------------------

    [Fact]
    public void Effective_FlagBeatsSettings_SettingsBeatDefault()
    {
        var s = ThemeSettings.Parse("""{"theme":"mocha"}""");
        Assert.Equal("latte", s.Effective("latte").Name);
        Assert.Equal("mocha", s.Effective(null).Name);
        Assert.Equal("terminal", ThemeSettings.Defaults.Effective(null).Name);
    }

    [Fact]
    public void Effective_UnknownThemeInSettings_FallsBackToTheDefault_WithAWarning()
    {
        var (name, warnings) = ThemeSettings.Parse("""{"theme":"nope"}""").Effective(null);
        Assert.Equal("terminal", name);
        Assert.Contains(warnings, w => w.Contains("'nope'"));
    }

    [Fact]
    public void Effective_UnknownFlag_IsReturnedAsIs_ForTheCallerToReject()
    {
        var s = ThemeSettings.Parse("{}");
        var (name, _) = s.Effective("nope");
        Assert.Equal("nope", name);
        Assert.False(s.Registry.Contains(name));
    }

    [Fact]
    public void Effective_ACustomThemeCanBeChosen_ByFlagOrSettings()
    {
        var s = ThemeSettings.Parse("""{"theme":"mine","themes":{"mine":{"extends":"mocha"}}}""");
        Assert.Equal("mine", s.Effective(null).Name);
        Assert.Empty(s.Effective(null).Warnings);
        Assert.True(s.Registry.Contains(s.Effective("mine").Name));
    }

    // ---- the registry ---------------------------------------------------------------------------------

    [Fact]
    public void Registry_ListsBuiltInsFirst_ThenCustomThemes_AndResolvesBoth()
    {
        var registry = ThemeSettings.Parse(Mine).Registry;
        Assert.Equal([.. ThemeCatalog.Names, "mine"], registry.Names);

        var custom = registry.Resolve("mine", () => throw new InvalidOperationException("must not ask the terminal"));
        Assert.Equal(ThemeKind.Palette, custom.Kind);
        Assert.Equal(0x112233, custom.Definition!.Colors.Accent);

        Assert.Equal(ThemeKind.Terminal, registry.Resolve("terminal", () => true).Kind);
        Assert.Same(ThemeCatalog.Mocha, registry.Resolve("mocha", () => true).Definition);
        Assert.Throws<ArgumentException>(() => registry.Resolve("nope", () => true));
    }
}
