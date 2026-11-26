namespace Dsm.Themes;

/// <summary>
/// The built-in themes: terminal (the default: the terminal's own palette, so the terminal's theme restyles the app),
/// catppuccin (picks Mocha or Latte from the terminal's background), the palette themes below by name, and classic
/// (Terminal.Gui's look).
/// </summary>
/// <remarks>
/// Every palette uses the official colours of its theme (see the source named on each group). The nine slots are
/// filled the same way everywhere: background = the theme's background, text = its foreground, subtle = a dimmer
/// foreground, muted = its comment/disabled grey, field = a slightly lifted surface, accent = its blue (or main accent),
/// selection = its purple/magenta, hotkey = its yellow/gold, error = its red.
/// </remarks>
public static class ThemeCatalog
{
    public const string Default = "terminal";

    // ThemePalette order: background, text, subtle, muted, field, accent, selection, hotkey, error.

    // Catppuccin: https://github.com/catppuccin/catppuccin (base, text, subtext0, overlay0, surface0, blue, mauve, yellow, red).
    public static readonly ThemeDefinition Mocha = new("mocha", Dark: true,
        new(0x1e1e2e, 0xcdd6f4, 0xa6adc8, 0x6c7086, 0x313244, 0x89b4fa, 0xcba6f7, 0xf9e2af, 0xf38ba8));

    public static readonly ThemeDefinition Macchiato = new("macchiato", Dark: true,
        new(0x24273a, 0xcad3f5, 0xa5adcb, 0x6e738d, 0x363a4f, 0x8aadf4, 0xc6a0f6, 0xeed49f, 0xed8796));

    public static readonly ThemeDefinition Frappe = new("frappe", Dark: true,
        new(0x303446, 0xc6d0f5, 0xa5adce, 0x737994, 0x414559, 0x8caaee, 0xca9ee6, 0xe5c890, 0xe78284));

    public static readonly ThemeDefinition Latte = new("latte", Dark: false,
        new(0xeff1f5, 0x4c4f69, 0x6c6f85, 0x9ca0b0, 0xccd0da, 0x1e66f5, 0x8839ef, 0xdf8e1d, 0xd20f39));

    // Dracula: github.com/dracula/vim autoload/dracula.vim. Its "blue" is purple, so the accent is purple and the selection pink.
    public static readonly ThemeDefinition Dracula = new("dracula", Dark: true,
        new(0x282a36, 0xf8f8f2, 0x6272a4, 0x44475a, 0x343746, 0xbd93f9, 0xff79c6, 0xf1fa8c, 0xff5555));

    // Tokyo Night: github.com/folke/tokyonight.nvim (colors/storm.lua, colors/night.lua, extras/lua/tokyonight_day.lua).
    // Night is Storm with a darker background; the field colour on Storm is fg_gutter, because bg_highlight is barely lighter there.
    public static readonly ThemeDefinition TokyoNight = new("tokyo-night", Dark: true,
        new(0x1a1b26, 0xc0caf5, 0xa9b1d6, 0x565f89, 0x292e42, 0x7aa2f7, 0xbb9af7, 0xe0af68, 0xf7768e));

    public static readonly ThemeDefinition TokyoNightStorm = new("tokyo-night-storm", Dark: true,
        new(0x24283b, 0xc0caf5, 0xa9b1d6, 0x565f89, 0x3b4261, 0x7aa2f7, 0xbb9af7, 0xe0af68, 0xf7768e));

    public static readonly ThemeDefinition TokyoNightDay = new("tokyo-night-day", Dark: false,
        new(0xe1e2e7, 0x3760bf, 0x6172b0, 0x848cb5, 0xc4c8da, 0x2e7de9, 0x9854f1, 0x8c6c3e, 0xf52a65));

    // Solarized: the value table in github.com/altercation/solarized README.md. Body text is base0 on dark and base00 on light.
    public static readonly ThemeDefinition SolarizedDark = new("solarized-dark", Dark: true,
        new(0x002b36, 0x839496, 0x657b83, 0x586e75, 0x073642, 0x268bd2, 0xd33682, 0xb58900, 0xdc322f));

    public static readonly ThemeDefinition SolarizedLight = new("solarized-light", Dark: false,
        new(0xfdf6e3, 0x657b83, 0x839496, 0x93a1a1, 0xeee8d5, 0x268bd2, 0xd33682, 0xb58900, 0xdc322f));

    // Gruvbox (medium contrast): github.com/morhetz/gruvbox colors/gruvbox.vim. The light theme uses the faded accents.
    public static readonly ThemeDefinition GruvboxDark = new("gruvbox-dark", Dark: true,
        new(0x282828, 0xebdbb2, 0xa89984, 0x928374, 0x3c3836, 0x83a598, 0xd3869b, 0xfabd2f, 0xfb4934));

    public static readonly ThemeDefinition GruvboxLight = new("gruvbox-light", Dark: false,
        new(0xfbf1c7, 0x3c3836, 0x7c6f64, 0x928374, 0xebdbb2, 0x076678, 0x8f3f71, 0xb57614, 0x9d0006));

    // Nord: github.com/nordtheme/nord src/nord.css. Nord has no dimmer foreground, so subtle is nord9 (frost blue);
    // muted is nord3, which the palette documents as the colour of disabled elements.
    public static readonly ThemeDefinition Nord = new("nord", Dark: true,
        new(0x2e3440, 0xd8dee9, 0x81a1c1, 0x4c566a, 0x3b4252, 0x88c0d0, 0xb48ead, 0xebcb8b, 0xbf616a));

    // One Dark: github.com/joshdick/onedark.vim (colors/onedark.vim and autoload/onedark.vim); field is its visual_grey.
    public static readonly ThemeDefinition OneDark = new("one-dark", Dark: true,
        new(0x282c34, 0xabb2bf, 0x5c6370, 0x4b5263, 0x3e4452, 0x61afef, 0xc678dd, 0xe5c07b, 0xe06c75));

    // Rose Pine: github.com/rose-pine/neovim lua/rose-pine/palette.lua (base, text, subtle, muted, overlay, foam/pine, iris, gold, love).
    public static readonly ThemeDefinition RosePine = new("rose-pine", Dark: true,
        new(0x191724, 0xe0def4, 0x908caa, 0x6e6a86, 0x26233a, 0x9ccfd8, 0xc4a7e7, 0xf6c177, 0xeb6f92));

    public static readonly ThemeDefinition RosePineMoon = new("rose-pine-moon", Dark: true,
        new(0x232136, 0xe0def4, 0x908caa, 0x6e6a86, 0x393552, 0x9ccfd8, 0xc4a7e7, 0xf6c177, 0xeb6f92));

    // Dawn's overlay is almost the same as its base, so the field is its highlight_med instead.
    public static readonly ThemeDefinition RosePineDawn = new("rose-pine-dawn", Dark: false,
        new(0xfaf4ed, 0x464261, 0x797593, 0x9893a5, 0xdfdad9, 0x286983, 0x907aa9, 0xea9d34, 0xb4637a));

    /// <summary>Every palette theme, in the order they are listed. A custom theme can extend any of them.</summary>
    public static readonly ThemeDefinition[] Palettes =
    [
        Mocha, Macchiato, Frappe, Latte,
        Dracula,
        TokyoNight, TokyoNightStorm, TokyoNightDay,
        SolarizedDark, SolarizedLight,
        GruvboxDark, GruvboxLight,
        Nord,
        OneDark,
        RosePine, RosePineMoon, RosePineDawn,
    ];

    public static readonly string[] Names = ["terminal", "catppuccin", .. Palettes.Select(p => p.Name), "classic"];

    /// <param name="name">One of <see cref="Names"/>.</param>
    /// <param name="terminalIsDark">Asked only for "catppuccin", the one theme that depends on the terminal (it can take a moment).</param>
    /// <exception cref="ArgumentException">The name is not a built-in theme.</exception>
    public static ResolvedTheme Resolve(string name, Func<bool> terminalIsDark) => name switch
    {
        "classic" => new(ThemeKind.Classic, null),
        "terminal" => new(ThemeKind.Terminal, null),
        "catppuccin" => new(ThemeKind.Palette, terminalIsDark() ? Mocha : Latte),
        _ => Palettes.FirstOrDefault(p => p.Name == name) is { } palette
            ? new(ThemeKind.Palette, palette)
            : throw new ArgumentException($"unknown theme '{name}'", nameof(name)),
    };
}
