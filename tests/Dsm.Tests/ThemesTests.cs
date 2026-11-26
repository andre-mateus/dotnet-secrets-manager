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
        Assert.Equal(["terminal", "catppuccin", "mocha", "macchiato", "frappe", "latte", "classic"], ThemeCatalog.Names);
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
    };

    [Theory]
    [MemberData(nameof(Palettes))]
    public void BuiltInPalettes_KeepTheirColours(string name, int[] expected)
    {
        var c = Resolve(name).Definition!.Colors;
        int[] actual = [c.Background, c.Text, c.Subtle, c.Muted, c.Field, c.Accent, c.Selection, c.Hotkey, c.Error];
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void Flavours_AreMarkedDarkOrLight()
    {
        Assert.True(ThemeCatalog.Mocha.Dark);
        Assert.True(ThemeCatalog.Macchiato.Dark);
        Assert.True(ThemeCatalog.Frappe.Dark);
        Assert.False(ThemeCatalog.Latte.Dark);
    }

    [Fact]
    public void Resolve_Catppuccin_FollowsTheTerminalBackground()
    {
        Assert.Same(ThemeCatalog.Mocha, ThemeCatalog.Resolve("catppuccin", () => true).Definition);
        Assert.Same(ThemeCatalog.Latte, ThemeCatalog.Resolve("catppuccin", () => false).Definition);
    }

    [Theory]
    [InlineData("mocha")]
    [InlineData("macchiato")]
    [InlineData("frappe")]
    [InlineData("latte")]
    public void Resolve_ANamedFlavour_NeverAsksTheTerminal(string name)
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
