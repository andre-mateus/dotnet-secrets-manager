namespace Dsm.Themes;

/// <summary>The themes you can choose: the built-in ones, then the custom ones from settings.json.</summary>
public sealed class ThemeRegistry(IReadOnlyDictionary<string, ThemeDefinition> custom)
{
    public IReadOnlyList<string> Names { get; } = [.. ThemeCatalog.Names, .. custom.Keys];

    public bool Contains(string name) => Names.Contains(name);

    /// <param name="terminalIsDark">Asked only for "catppuccin", the one theme that depends on the terminal (it can take a moment).</param>
    /// <exception cref="ArgumentException">The name is neither built in nor a custom theme.</exception>
    public ResolvedTheme Resolve(string name, Func<bool> terminalIsDark) =>
        custom.TryGetValue(name, out var definition)
            ? new(ThemeKind.Palette, definition)
            : ThemeCatalog.Resolve(name, terminalIsDark);
}
