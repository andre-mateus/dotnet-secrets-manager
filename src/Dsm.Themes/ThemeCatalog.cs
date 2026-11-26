namespace Dsm.Themes;

/// <summary>
/// The built-in themes: terminal (the default: the terminal's own palette, so the terminal's theme restyles the app),
/// catppuccin (picks Mocha or Latte from the terminal's background), the four Catppuccin flavours by name, and
/// classic (Terminal.Gui's look).
/// </summary>
public static class ThemeCatalog
{
    public const string Default = "terminal";

    public static readonly string[] Names = ["terminal", "catppuccin", "mocha", "macchiato", "frappe", "latte", "classic"];

    // The nine colours the UI uses from each flavour (official Catppuccin hex values), in ThemePalette order:
    // background(base), text, subtle(subtext0), muted(overlay0), field(surface0), accent(blue), selection(mauve), hotkey(yellow), error(red).
    public static readonly ThemeDefinition Mocha = new("mocha", Dark: true,
        new(0x1e1e2e, 0xcdd6f4, 0xa6adc8, 0x6c7086, 0x313244, 0x89b4fa, 0xcba6f7, 0xf9e2af, 0xf38ba8));

    public static readonly ThemeDefinition Macchiato = new("macchiato", Dark: true,
        new(0x24273a, 0xcad3f5, 0xa5adcb, 0x6e738d, 0x363a4f, 0x8aadf4, 0xc6a0f6, 0xeed49f, 0xed8796));

    public static readonly ThemeDefinition Frappe = new("frappe", Dark: true,
        new(0x303446, 0xc6d0f5, 0xa5adce, 0x737994, 0x414559, 0x8caaee, 0xca9ee6, 0xe5c890, 0xe78284));

    public static readonly ThemeDefinition Latte = new("latte", Dark: false,
        new(0xeff1f5, 0x4c4f69, 0x6c6f85, 0x9ca0b0, 0xccd0da, 0x1e66f5, 0x8839ef, 0xdf8e1d, 0xd20f39));

    /// <summary>The palette themes a custom theme can extend.</summary>
    public static readonly ThemeDefinition[] Flavours = [Mocha, Macchiato, Frappe, Latte];

    /// <param name="name">One of <see cref="Names"/>.</param>
    /// <param name="terminalIsDark">Asked only for "catppuccin", the one theme that depends on the terminal (it can take a moment).</param>
    /// <exception cref="ArgumentException">The name is not a built-in theme.</exception>
    public static ResolvedTheme Resolve(string name, Func<bool> terminalIsDark) => name switch
    {
        "classic" => new(ThemeKind.Classic, null),
        "terminal" => new(ThemeKind.Terminal, null),
        "mocha" => new(ThemeKind.Palette, Mocha),
        "macchiato" => new(ThemeKind.Palette, Macchiato),
        "frappe" => new(ThemeKind.Palette, Frappe),
        "latte" => new(ThemeKind.Palette, Latte),
        "catppuccin" => new(ThemeKind.Palette, terminalIsDark() ? Mocha : Latte),
        _ => throw new ArgumentException($"unknown theme '{name}'", nameof(name)),
    };
}
