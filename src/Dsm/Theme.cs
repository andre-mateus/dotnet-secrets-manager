using Terminal.Gui.App;
using Terminal.Gui.Configuration;
using Terminal.Gui.Drawing;
using Attr = Terminal.Gui.Drawing.Attribute;

namespace Dsm;

/// <summary>
/// catppuccin (default) / mocha / macchiato / frappe / latte: bundled true-colour Catppuccin foregrounds on the terminal's own
/// background ("catppuccin" picks Mocha or Latte from that background). terminal: the terminal's own ANSI 16 palette, so any terminal theme restyles the app.
/// classic: Terminal.Gui's built-in look.
/// </summary>
public static class Theme
{
    public const string Default = "catppuccin";
    public static readonly string[] Names = ["catppuccin", "mocha", "macchiato", "frappe", "latte", "terminal", "classic"];

    // The subset of each flavor the UI uses (official Catppuccin hex values).
    sealed record Palette(int Base, int Text, int Subtext0, int Overlay0, int Surface0, int Surface1, int Blue, int Yellow, int Red, int Mauve);

    static readonly Palette Mocha = new(0x1e1e2e, 0xcdd6f4, 0xa6adc8, 0x6c7086, 0x313244, 0x45475a, 0x89b4fa, 0xf9e2af, 0xf38ba8, 0xcba6f7);
    static readonly Palette Macchiato = new(0x24273a, 0xcad3f5, 0xa5adcb, 0x6e738d, 0x363a4f, 0x494d64, 0x8aadf4, 0xeed49f, 0xed8796, 0xc6a0f6);
    static readonly Palette Frappe = new(0x303446, 0xc6d0f5, 0xa5adce, 0x737994, 0x414559, 0x51576d, 0x8caaee, 0xe5c890, 0xe78284, 0xca9ee6);
    static readonly Palette Latte = new(0xeff1f5, 0x4c4f69, 0x6c6f85, 0x9ca0b0, 0xccd0da, 0xbcc0cc, 0x1e66f5, 0xdf8e1d, 0xd20f39, 0x8839ef);

    public static void Apply(IApplication app, string name)
    {
        switch (name)
        {
            case "classic":
                return;
            case "terminal":
                // 16-colour mode sends "ANSI blue" etc. instead of fixed RGB, so the terminal's palette decides the real colours.
                app.Driver!.Force16Colors = true;
                Install(TerminalScheme(), TerminalError());
                return;
            default:
                var (normal, error) = Catppuccin(name switch
                {
                    "mocha" => Mocha,
                    "macchiato" => Macchiato,
                    "frappe" => Frappe,
                    "latte" => Latte,
                    _ => TerminalIsDark(app) ? Mocha : Latte,
                });
                Install(normal, error);
                return;
        }
    }

    static void Install(Scheme normal, Scheme error)
    {
        foreach (var schemeName in SchemeManager.GetSchemeNames().ToList())
            SchemeManager.AddScheme(schemeName, schemeName == "Error" ? error : normal);
    }

    // The terminal answers a background-colour query shortly after start; wait a moment for it. No answer -> assume dark.
    static bool TerminalIsDark(IApplication app)
    {
        for (var i = 0; i < 10 && app.Driver!.DefaultAttribute is null; i++) Thread.Sleep(30);
        return app.Driver!.DefaultAttribute is not { } d || d.Background.A == 0 || d.Background.IsDarkColor();
    }

    static Color Rgb(int hex) => new((hex >> 16) & 0xff, (hex >> 8) & 0xff, hex & 0xff);

    static Attr At(int fg, int bg) => new(Rgb(fg), Rgb(bg));

    static Attr OnTerminalBg(int fg) => new(Rgb(fg), Color.None);

    static Attr AtUnderlined(int fg, int bg) => new(Rgb(fg), Rgb(bg), TextStyle.Underline);

    static (Scheme Normal, Scheme Error) Catppuccin(Palette p)
    {
        var normal = new Scheme
        {
            // Plain areas use the terminal's own background (Color.None) so glass/tint/transparency shows through;
            // Catppuccin supplies the foreground colours. Selected rows and input fields keep solid colours for contrast.
            Normal = OnTerminalBg(p.Text),
            HotNormal = OnTerminalBg(p.Yellow),
            Focus = At(p.Base, p.Blue),
            HotFocus = AtUnderlined(p.Base, p.Blue),
            Active = OnTerminalBg(p.Blue),
            HotActive = new Attr(Rgb(p.Yellow), Color.None, TextStyle.Underline),
            // Highlight = selection / hover. A clear accent (mauve), not a surface shade, so it stands out on any background.
            Highlight = At(p.Base, p.Mauve),
            Editable = At(p.Text, p.Surface0),
            ReadOnly = OnTerminalBg(p.Subtext0),
            Disabled = OnTerminalBg(p.Overlay0),
        };
        var error = new Scheme(normal)
        {
            Normal = OnTerminalBg(p.Red),
            Focus = At(p.Base, p.Red),
            HotFocus = AtUnderlined(p.Base, p.Red),
        };
        return (normal, error);
    }

    static Scheme TerminalScheme() => new()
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

    static Scheme TerminalError() => new(TerminalScheme())
    {
        Normal = new Attr(ColorName16.BrightRed, Color.None),
        Focus = new Attr(ColorName16.Black, ColorName16.Red),
        HotFocus = new Attr(ColorName16.Black, ColorName16.Red, TextStyle.Underline),
    };
}
