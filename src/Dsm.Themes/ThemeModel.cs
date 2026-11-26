namespace Dsm.Themes;

/// <summary>
/// The nine colours a theme provides, as 0xRRGGBB. The names say what a colour is for, not which palette it comes from,
/// so any palette fits. Plain areas are drawn on the terminal's own background; these are the foregrounds and accents.
/// </summary>
/// <param name="Background">Text drawn on an accent: selected rows, focused buttons. Dark in a dark theme.</param>
/// <param name="Text">Normal text.</param>
/// <param name="Subtle">Read-only text.</param>
/// <param name="Muted">Disabled text.</param>
/// <param name="Field">Background of input fields.</param>
/// <param name="Accent">Focus: the focused row, the active button.</param>
/// <param name="Selection">Selected text and mouse hover.</param>
/// <param name="Hotkey">The underlined hotkey letters.</param>
/// <param name="Error">Error dialogs.</param>
public sealed record ThemePalette(int Background, int Text, int Subtle, int Muted, int Field, int Accent, int Selection, int Hotkey, int Error);

/// <summary>A named palette. <paramref name="Dark"/> says whether it is meant for a dark terminal background.</summary>
public sealed record ThemeDefinition(string Name, bool Dark, ThemePalette Colors);

/// <summary>What plain areas are drawn on.</summary>
public enum BackgroundMode
{
    /// <summary>The terminal's own background, so a tint, glass or transparency shows through. The default.</summary>
    Terminal,

    /// <summary>The theme's own background colour, painted solid. Has no effect on the terminal and classic themes.</summary>
    Theme,
}

public enum ThemeKind
{
    /// <summary>True-colour foregrounds from a <see cref="ThemeDefinition"/>.</summary>
    Palette,

    /// <summary>The terminal's own 16-colour palette, so whatever theme the terminal uses restyles the app.</summary>
    Terminal,

    /// <summary>Terminal.Gui's built-in look.</summary>
    Classic,
}

/// <summary>What a theme name stands for. <see cref="Definition"/> is set only for <see cref="ThemeKind.Palette"/>.</summary>
public sealed record ResolvedTheme(ThemeKind Kind, ThemeDefinition? Definition);
