using Dsm.Themes;
using Terminal.Gui.Drawing;
using Attr = Terminal.Gui.Drawing.Attribute;

namespace Dsm.Tests;

// These pin the look of the built-in themes. The UI cannot be seen in CI, so a colour that changes by accident
// has to fail here.
public class ThemesTests
{
    static Color Rgb(int hex) => new((hex >> 16) & 0xff, (hex >> 8) & 0xff, hex & 0xff);

    // bg = null means the terminal's own background (Color.None).
    static void AssertAttr(Attr? actual, int fg, int? bg, bool underline = false)
    {
        Assert.NotNull(actual);
        Assert.Equal(Rgb(fg), actual.Value.Foreground);
        Assert.Equal(bg is { } b ? Rgb(b) : Color.None, actual.Value.Background);
        Assert.Equal(underline ? TextStyle.Underline : TextStyle.None, actual.Value.Style);
    }

    static ResolvedTheme Resolve(string name) => ThemeCatalog.Resolve(name, () => throw new InvalidOperationException("the terminal must not be asked"));

    // ---- the catalogue --------------------------------------------------------------------------------

    [Fact]
    public void Names_AndDefault_AreStable()
    {
        Assert.Equal(
        [
            "terminal", "catppuccin", "mocha", "macchiato", "frappe", "latte", "dracula",
            "tokyo-night", "tokyo-night-storm", "tokyo-night-day", "solarized-dark", "solarized-light",
            "gruvbox-dark", "gruvbox-light", "nord", "one-dark", "rose-pine", "rose-pine-moon", "rose-pine-dawn", "classic",
        ], ThemeCatalog.Names);
        Assert.Equal("terminal", ThemeCatalog.Default); // follows the terminal's own theme unless told otherwise
        foreach (var name in ThemeCatalog.Names) Assert.NotNull(ThemeCatalog.Resolve(name, () => true));
    }

    // background, text, subtle, muted, field, accent, selection, hotkey, error
    public static TheoryData<string, int[]> Palettes => new()
    {
        { "mocha", [0x1e1e2e, 0xcdd6f4, 0xa6adc8, 0x6c7086, 0x313244, 0x89b4fa, 0xcba6f7, 0xf9e2af, 0xf38ba8] },
        { "macchiato", [0x24273a, 0xcad3f5, 0xa5adcb, 0x6e738d, 0x363a4f, 0x8aadf4, 0xc6a0f6, 0xeed49f, 0xed8796] },
        { "frappe", [0x303446, 0xc6d0f5, 0xa5adce, 0x737994, 0x414559, 0x8caaee, 0xca9ee6, 0xe5c890, 0xe78284] },
        { "latte", [0xeff1f5, 0x4c4f69, 0x6c6f85, 0x9ca0b0, 0xccd0da, 0x1e66f5, 0x8839ef, 0xdf8e1d, 0xd20f39] },
        { "dracula", [0x282a36, 0xf8f8f2, 0x6272a4, 0x44475a, 0x343746, 0xbd93f9, 0xff79c6, 0xf1fa8c, 0xff5555] },
        { "tokyo-night", [0x1a1b26, 0xc0caf5, 0xa9b1d6, 0x565f89, 0x292e42, 0x7aa2f7, 0xbb9af7, 0xe0af68, 0xf7768e] },
        { "tokyo-night-storm", [0x24283b, 0xc0caf5, 0xa9b1d6, 0x565f89, 0x3b4261, 0x7aa2f7, 0xbb9af7, 0xe0af68, 0xf7768e] },
        { "tokyo-night-day", [0xe1e2e7, 0x3760bf, 0x6172b0, 0x848cb5, 0xc4c8da, 0x2e7de9, 0x9854f1, 0x8c6c3e, 0xf52a65] },
        { "solarized-dark", [0x002b36, 0x839496, 0x657b83, 0x586e75, 0x073642, 0x268bd2, 0xd33682, 0xb58900, 0xdc322f] },
        { "solarized-light", [0xfdf6e3, 0x657b83, 0x839496, 0x93a1a1, 0xeee8d5, 0x268bd2, 0xd33682, 0xb58900, 0xdc322f] },
        { "gruvbox-dark", [0x282828, 0xebdbb2, 0xa89984, 0x928374, 0x3c3836, 0x83a598, 0xd3869b, 0xfabd2f, 0xfb4934] },
        { "gruvbox-light", [0xfbf1c7, 0x3c3836, 0x7c6f64, 0x928374, 0xebdbb2, 0x076678, 0x8f3f71, 0xb57614, 0x9d0006] },
        { "nord", [0x2e3440, 0xd8dee9, 0x81a1c1, 0x4c566a, 0x3b4252, 0x88c0d0, 0xb48ead, 0xebcb8b, 0xbf616a] },
        { "one-dark", [0x282c34, 0xabb2bf, 0x5c6370, 0x4b5263, 0x3e4452, 0x61afef, 0xc678dd, 0xe5c07b, 0xe06c75] },
        { "rose-pine", [0x191724, 0xe0def4, 0x908caa, 0x6e6a86, 0x26233a, 0x9ccfd8, 0xc4a7e7, 0xf6c177, 0xeb6f92] },
        { "rose-pine-moon", [0x232136, 0xe0def4, 0x908caa, 0x6e6a86, 0x393552, 0x9ccfd8, 0xc4a7e7, 0xf6c177, 0xeb6f92] },
        { "rose-pine-dawn", [0xfaf4ed, 0x464261, 0x797593, 0x9893a5, 0xdfdad9, 0x286983, 0x907aa9, 0xea9d34, 0xb4637a] },
    };

    public static TheoryData<string> PaletteNames => [.. ThemeCatalog.Palettes.Select(p => p.Name)];

    [Theory]
    [MemberData(nameof(Palettes))]
    public void BuiltInPalettes_KeepTheirColours(string name, int[] expected)
    {
        var c = Resolve(name).Definition!.Colors;
        int[] actual = [c.Background, c.Text, c.Subtle, c.Muted, c.Field, c.Accent, c.Selection, c.Hotkey, c.Error];
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void Palettes_AreMarkedDarkOrLight()
    {
        string[] light = ["latte", "tokyo-night-day", "solarized-light", "gruvbox-light", "rose-pine-dawn"];
        foreach (var palette in ThemeCatalog.Palettes) Assert.Equal(!light.Contains(palette.Name), palette.Dark);
    }

    [Fact]
    public void PaletteNames_AreUnique_AndNeverClashWithTheSpecialThemes()
    {
        var names = ThemeCatalog.Palettes.Select(p => p.Name).ToList();
        Assert.Equal(names.Count, names.Distinct().Count());
        Assert.DoesNotContain("terminal", names);
        Assert.DoesNotContain("classic", names);
        Assert.DoesNotContain("catppuccin", names);
        Assert.Equal(ThemeCatalog.Names.Length, ThemeCatalog.Names.Distinct().Count());
    }

    [Fact]
    public void Resolve_Catppuccin_FollowsTheTerminalBackground()
    {
        Assert.Same(ThemeCatalog.Mocha, ThemeCatalog.Resolve("catppuccin", () => true).Definition);
        Assert.Same(ThemeCatalog.Latte, ThemeCatalog.Resolve("catppuccin", () => false).Definition);
    }

    [Theory]
    [MemberData(nameof(PaletteNames))]
    public void Resolve_ANamedPalette_NeverAsksTheTerminal(string name)
    {
        var theme = Resolve(name);
        Assert.Equal(ThemeKind.Palette, theme.Kind);
        Assert.Equal(name, theme.Definition!.Name);
    }

    [Theory]
    [InlineData("terminal", ThemeKind.Terminal)]
    [InlineData("classic", ThemeKind.Classic)]
    public void Resolve_TerminalAndClassic_HaveNoPalette(string name, ThemeKind kind)
    {
        var theme = Resolve(name);
        Assert.Equal(kind, theme.Kind);
        Assert.Null(theme.Definition);
    }

    [Fact]
    public void Resolve_UnknownName_Throws() => Assert.Throws<ArgumentException>(() => ThemeCatalog.Resolve("nope", () => true));

    // ---- the schemes ----------------------------------------------------------------------------------

    [Fact]
    public void Build_AssignsEachColourToItsRole_Mocha()
    {
        var s = SchemeBuilder.Build(ThemeCatalog.Mocha.Colors);

        AssertAttr(s.Normal.Normal, 0xcdd6f4, null);
        AssertAttr(s.Normal.HotNormal, 0xf9e2af, null);
        AssertAttr(s.Normal.Focus, 0x1e1e2e, 0x89b4fa);
        AssertAttr(s.Normal.HotFocus, 0x1e1e2e, 0x89b4fa, underline: true);
        AssertAttr(s.Normal.Active, 0x89b4fa, null);
        AssertAttr(s.Normal.HotActive, 0xf9e2af, null, underline: true);
        AssertAttr(s.Normal.Highlight, 0x1e1e2e, 0xcba6f7);
        AssertAttr(s.Normal.Editable, 0xcdd6f4, 0x313244);
        AssertAttr(s.Normal.ReadOnly, 0xa6adc8, null);
        AssertAttr(s.Normal.Disabled, 0x6c7086, null);

        AssertAttr(s.Error.Normal, 0xf38ba8, null);
        AssertAttr(s.Error.Focus, 0x1e1e2e, 0xf38ba8);
        AssertAttr(s.Error.HotFocus, 0x1e1e2e, 0xf38ba8, underline: true);
        AssertAttr(s.Error.Highlight, 0x1e1e2e, 0xcba6f7); // the error scheme inherits the rest from the normal one
    }

    [Fact]
    public void Build_UsesTheLightPaletteTheSameWay_Latte()
    {
        var s = SchemeBuilder.Build(ThemeCatalog.Latte.Colors);

        AssertAttr(s.Normal.Normal, 0x4c4f69, null);
        AssertAttr(s.Normal.Focus, 0xeff1f5, 0x1e66f5);
        AssertAttr(s.Normal.Highlight, 0xeff1f5, 0x8839ef);
        AssertAttr(s.Normal.Editable, 0x4c4f69, 0xccd0da);
        AssertAttr(s.Error.Normal, 0xd20f39, null);
    }

    [Fact]
    public void Build_FollowsTheTerminalBackground_ByDefault()
    {
        var s = SchemeBuilder.Build(ThemeCatalog.Mocha.Colors);
        foreach (var plain in new Attr?[] { s.Normal.Normal, s.Normal.HotNormal, s.Normal.Active, s.Normal.HotActive, s.Normal.ReadOnly, s.Normal.Disabled, s.Error.Normal })
            Assert.Equal(Color.None, plain!.Value.Background);
    }

    [Fact]
    public void Build_ThemeBackground_PaintsPlainAreasSolid_AndLeavesTheForegroundsAlone()
    {
        var p = ThemeCatalog.Mocha.Colors;
        var s = SchemeBuilder.Build(p, BackgroundMode.Theme);

        AssertAttr(s.Normal.Normal, p.Text, p.Background);
        AssertAttr(s.Normal.HotNormal, p.Hotkey, p.Background);
        AssertAttr(s.Normal.Active, p.Accent, p.Background);
        AssertAttr(s.Normal.HotActive, p.Hotkey, p.Background, underline: true);
        AssertAttr(s.Normal.ReadOnly, p.Subtle, p.Background);
        AssertAttr(s.Normal.Disabled, p.Muted, p.Background);
        AssertAttr(s.Error.Normal, p.Error, p.Background);

        // These were solid already and do not change.
        AssertAttr(s.Normal.Focus, p.Background, p.Accent);
        AssertAttr(s.Normal.Highlight, p.Background, p.Selection);
        AssertAttr(s.Normal.Editable, p.Text, p.Field);
    }

    [Fact]
    public void Terminal_UsesTheAnsiColours_AndTheTerminalsOwnBackground()
    {
        var s = SchemeBuilder.Terminal();

        Assert.Equal(new Attr(Color.None, Color.None), s.Normal.Normal);
        Assert.Equal(new Attr(ColorName16.BrightYellow, Color.None), s.Normal.HotNormal);
        Assert.Equal(new Attr(ColorName16.Black, ColorName16.Blue), s.Normal.Focus);
        Assert.Equal(new Attr(ColorName16.Black, ColorName16.Magenta), s.Normal.Highlight);
        Assert.Equal(new Attr(Color.None, ColorName16.DarkGray), s.Normal.Editable);
        Assert.Equal(new Attr(ColorName16.Gray, Color.None), s.Normal.ReadOnly);
        Assert.Equal(new Attr(ColorName16.DarkGray, Color.None), s.Normal.Disabled);
        Assert.Equal(new Attr(ColorName16.BrightRed, Color.None), s.Error.Normal);
        Assert.Equal(new Attr(ColorName16.Black, ColorName16.Red), s.Error.Focus);
    }
}
