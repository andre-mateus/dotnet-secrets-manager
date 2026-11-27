using Dsm.Core;
using Dsm.Themes;
using Terminal.Gui.Drawing;

namespace Dsm.Tests;

public class SyntaxStyleTests
{
    public static TheoryData<string> PaletteNames => [.. ThemeCatalog.Palettes.Select(p => p.Name)];

    static Color Rgb(int hex) => new((hex >> 16) & 0xff, (hex >> 8) & 0xff, hex & 0xff);

    static ThemePalette Palette(string name) => ThemeCatalog.Palettes.Single(p => p.Name == name).Colors;

    [Fact]
    public void Mocha_UsesItsOwnColours_ForEveryKindOfText()
    {
        var c = Palette("mocha");
        var style = SyntaxStyle.From(c);
        Assert.Equal(Rgb(c.Accent), style.ForegroundFor(JsonToken.Key));
        Assert.Equal(Rgb(c.Selection), style.ForegroundFor(JsonToken.Number));
        Assert.Equal(Rgb(c.Hotkey), style.ForegroundFor(JsonToken.Keyword));
        Assert.Equal(Rgb(c.Subtle), style.ForegroundFor(JsonToken.Comment));
        Assert.Equal(Rgb(c.Subtle), style.ForegroundFor(JsonToken.Punctuation));
    }

    [Fact]
    public void Strings_AndPlainText_AreNeverRecoloured()
    {
        foreach (var palette in ThemeCatalog.Palettes)
        {
            var style = SyntaxStyle.From(palette.Colors);
            Assert.Null(style.ForegroundFor(JsonToken.String));
            Assert.Null(style.ForegroundFor(JsonToken.Plain));
        }
    }

    // The point of the safety rule: a colour is used only when it can be read on the editor background.
    [Theory]
    [MemberData(nameof(PaletteNames))]
    public void EveryColourUsed_IsReadableOnTheField_AndEveryColourDropped_Was_Not(string name)
    {
        var c = Palette(name);
        var style = SyntaxStyle.From(c);
        (JsonToken Token, int Slot)[] mapping =
            [(JsonToken.Key, c.Accent), (JsonToken.Number, c.Selection), (JsonToken.Keyword, c.Hotkey), (JsonToken.Comment, c.Subtle), (JsonToken.Punctuation, c.Subtle)];

        foreach (var (token, slot) in mapping)
        {
            var enough = ColorMath.Contrast(slot, c.Field) >= SyntaxStyle.MinimumContrast;
            if (enough) Assert.Equal(Rgb(slot), style.ForegroundFor(token));
            else Assert.Null(style.ForegroundFor(token));
        }
    }

    [Fact]
    public void ALightThemesWeakColour_FallsBackToPlainText()
    {
        // Latte's gold (the "hotkey" colour) is only 1.7:1 on its field, so true/false/null stay plain there.
        Assert.Null(SyntaxStyle.From(Palette("latte")).ForegroundFor(JsonToken.Keyword));
        // ...while its blue names are fine.
        Assert.NotNull(SyntaxStyle.From(Palette("latte")).ForegroundFor(JsonToken.Key));
    }

    [Fact]
    public void MostThemes_ColourMostThings()
    {
        // A guard against the safety rule quietly turning the feature off: the dark themes keep all five colours.
        foreach (var name in new[] { "mocha", "macchiato", "tokyo-night", "gruvbox-dark", "rose-pine" })
        {
            var style = SyntaxStyle.From(Palette(name));
            foreach (var token in new[] { JsonToken.Key, JsonToken.Number, JsonToken.Keyword, JsonToken.Comment, JsonToken.Punctuation })
                Assert.True(style.ForegroundFor(token) is not null, $"{name}: {token} lost its colour");
        }
    }

    [Fact]
    public void PlainStyle_HasNoColours_AndTheTerminalStyleHasAll()
    {
        var kinds = new[] { JsonToken.Key, JsonToken.Number, JsonToken.Keyword, JsonToken.Comment, JsonToken.Punctuation };
        Assert.All(kinds, k => Assert.Null(SyntaxStyle.Plain.ForegroundFor(k)));
        Assert.All(kinds, k => Assert.NotNull(SyntaxStyle.Ansi().ForegroundFor(k)));
        Assert.Null(SyntaxStyle.Ansi().ForegroundFor(JsonToken.String));
    }
}
