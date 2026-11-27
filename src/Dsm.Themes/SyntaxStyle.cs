using Dsm.Core;
using Terminal.Gui.Drawing;

namespace Dsm.Themes;

/// <summary>
/// The foreground colour of each kind of JSON text in the editors, taken from the active theme. A token with no colour is
/// drawn like ordinary text. The background is always the editor's own field colour.
/// </summary>
public sealed class SyntaxStyle
{
    /// <summary>
    /// A theme colour is only used when it contrasts with the editor background at least this much; otherwise that kind of
    /// text is drawn as plain text, so no theme can make the JSON hard to read. (3 is the usual comfortable level; some soft
    /// themes, such as Tokyo Night Day, only reach about 2.5 for their accent colours.)
    /// </summary>
    public const double MinimumContrast = 2.5;

    readonly Color?[] _foreground = new Color?[7]; // one per JsonToken

    /// <summary>No colouring at all: every token looks like plain text.</summary>
    public static SyntaxStyle Plain => new();

    /// <summary>The foreground for <paramref name="token"/>, or null to draw it like ordinary text.</summary>
    public Color? ForegroundFor(JsonToken token) => _foreground[(int)token];

    /// <summary>
    /// Colours from a palette: property names in the accent colour, numbers in the selection colour, true/false/null in the
    /// hotkey colour, comments and punctuation in the dimmer "subtle" colour. Strings stay plain text. A colour that does not
    /// contrast enough with the field is dropped.
    /// </summary>
    public static SyntaxStyle From(ThemePalette p)
    {
        var style = new SyntaxStyle();
        void Use(JsonToken token, int rgb)
        {
            if (ColorMath.Contrast(rgb, p.Field) >= MinimumContrast) style._foreground[(int)token] = new Color((rgb >> 16) & 0xff, (rgb >> 8) & 0xff, rgb & 0xff);
        }

        Use(JsonToken.Key, p.Accent);
        Use(JsonToken.Number, p.Selection);
        Use(JsonToken.Keyword, p.Hotkey);
        Use(JsonToken.Comment, p.Subtle);
        Use(JsonToken.Punctuation, p.Subtle);
        return style;
    }

    /// <summary>
    /// For the terminal theme, whose colours are the terminal's own 16 ANSI colours: the usual editor convention (blue names,
    /// magenta numbers, yellow keywords). What they look like, and how well they read, is up to the terminal's palette.
    /// </summary>
    public static SyntaxStyle Ansi()
    {
        var style = new SyntaxStyle();
        style._foreground[(int)JsonToken.Key] = new Color(ColorName16.BrightBlue);
        style._foreground[(int)JsonToken.Number] = new Color(ColorName16.BrightMagenta);
        style._foreground[(int)JsonToken.Keyword] = new Color(ColorName16.BrightYellow);
        style._foreground[(int)JsonToken.Comment] = new Color(ColorName16.BrightGreen);
        style._foreground[(int)JsonToken.Punctuation] = new Color(ColorName16.Gray);
        return style;
    }
}
