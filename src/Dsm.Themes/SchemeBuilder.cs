using Terminal.Gui.Drawing;
using Attr = Terminal.Gui.Drawing.Attribute;

namespace Dsm.Themes;

/// <summary>The two Terminal.Gui schemes a theme needs: the normal one, and the one error dialogs use.</summary>
public sealed record ThemeSchemes(Scheme Normal, Scheme Error);

/// <summary>Turns theme colours into Terminal.Gui schemes. This is the only place that knows which colour goes in which role.</summary>
public static class SchemeBuilder
{
    /// <summary>
    /// True-colour foregrounds from <paramref name="p"/>. Plain areas are drawn on the terminal's own background (so a tint,
    /// glass or transparency shows through), or, with <see cref="BackgroundMode.Theme"/>, on the palette's solid background.
    /// </summary>
    public static ThemeSchemes Build(ThemePalette p, BackgroundMode background = BackgroundMode.Terminal)
    {
        Color? plainBackground = background == BackgroundMode.Theme ? Rgb(p.Background) : null;
        Attr Plain(int fg) => new(Rgb(fg), plainBackground ?? Color.None);

        var normal = new Scheme
        {
            // Selected rows and input fields always keep solid colours, for contrast.
            Normal = Plain(p.Text),
            HotNormal = Plain(p.Hotkey),
            Focus = At(p.Background, p.Accent),
            HotFocus = AtUnderlined(p.Background, p.Accent),
            Active = Plain(p.Accent),
            HotActive = new Attr(Rgb(p.Hotkey), plainBackground ?? Color.None, TextStyle.Underline),
            // Highlight = selection / hover. A clear accent, not a surface shade, so it stands out on any background.
            Highlight = At(p.Background, p.Selection),
            Editable = At(p.Text, p.Field),
            ReadOnly = Plain(p.Subtle),
            Disabled = Plain(p.Muted),
        };
        var error = new Scheme(normal)
        {
            Normal = Plain(p.Error),
            Focus = At(p.Background, p.Error),
            HotFocus = AtUnderlined(p.Background, p.Error),
        };
        return new(normal, error);
    }

    /// <summary>The terminal's own 16 ANSI colours, so whatever theme the terminal uses restyles the app.</summary>
    public static ThemeSchemes Terminal()
    {
        var normal = new Scheme
        {
            Normal = new Attr(Color.None, Color.None),
            HotNormal = new Attr(ColorName16.BrightYellow, Color.None),
            Focus = new Attr(ColorName16.Black, ColorName16.Blue),
            HotFocus = new Attr(ColorName16.Black, ColorName16.Blue, TextStyle.Underline),
            Active = new Attr(ColorName16.Blue, Color.None),
            HotActive = new Attr(ColorName16.BrightYellow, Color.None, TextStyle.Underline),
            Highlight = new Attr(ColorName16.Black, ColorName16.Magenta),
            Editable = new Attr(Color.None, ColorName16.DarkGray),
            ReadOnly = new Attr(ColorName16.Gray, Color.None),
            Disabled = new Attr(ColorName16.DarkGray, Color.None),
        };
        var error = new Scheme(normal)
        {
            Normal = new Attr(ColorName16.BrightRed, Color.None),
            Focus = new Attr(ColorName16.Black, ColorName16.Red),
            HotFocus = new Attr(ColorName16.Black, ColorName16.Red, TextStyle.Underline),
        };
        return new(normal, error);
    }

    static Color Rgb(int hex) => new((hex >> 16) & 0xff, (hex >> 8) & 0xff, hex & 0xff);

    static Attr At(int fg, int bg) => new(Rgb(fg), Rgb(bg));

    static Attr AtUnderlined(int fg, int bg) => new(Rgb(fg), Rgb(bg), TextStyle.Underline);
}
