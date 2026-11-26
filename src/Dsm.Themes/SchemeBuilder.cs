using Terminal.Gui.Drawing;
using Attr = Terminal.Gui.Drawing.Attribute;

namespace Dsm.Themes;

/// <summary>The two Terminal.Gui schemes a theme needs: the normal one, and the one error dialogs use.</summary>
public sealed record ThemeSchemes(Scheme Normal, Scheme Error);

/// <summary>Turns theme colours into Terminal.Gui schemes. This is the only place that knows which colour goes in which role.</summary>
public static class SchemeBuilder
{
    /// <summary>True-colour foregrounds from <paramref name="p"/> on the terminal's own background.</summary>
    public static ThemeSchemes Build(ThemePalette p)
    {
        var normal = new Scheme
        {
            // Plain areas use the terminal's own background (Color.None) so glass/tint/transparency shows through;
            // the palette supplies the foreground colours. Selected rows and input fields keep solid colours for contrast.
            Normal = OnTerminalBackground(p.Text),
            HotNormal = OnTerminalBackground(p.Hotkey),
            Focus = At(p.Background, p.Accent),
            HotFocus = AtUnderlined(p.Background, p.Accent),
            Active = OnTerminalBackground(p.Accent),
            HotActive = new Attr(Rgb(p.Hotkey), Color.None, TextStyle.Underline),
            // Highlight = selection / hover. A clear accent, not a surface shade, so it stands out on any background.
            Highlight = At(p.Background, p.Selection),
            Editable = At(p.Text, p.Field),
            ReadOnly = OnTerminalBackground(p.Subtle),
            Disabled = OnTerminalBackground(p.Muted),
        };
        var error = new Scheme(normal)
        {
            Normal = OnTerminalBackground(p.Error),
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

    static Attr OnTerminalBackground(int fg) => new(Rgb(fg), Color.None);

    static Attr AtUnderlined(int fg, int bg) => new(Rgb(fg), Rgb(bg), TextStyle.Underline);
}
