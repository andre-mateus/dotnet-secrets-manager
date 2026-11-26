namespace Dsm.Themes;

/// <summary>
/// What the settings screen works with: the themes you can choose, the one in use, and saving a choice to settings.json.
/// The background setting is deliberately not changeable here; it is edited in the file.
/// </summary>
public sealed class ThemeSettingsStore(string path, ThemeSettings settings, string activeTheme)
{
    /// <summary>The settings.json this store reads and writes.</summary>
    public string Path => path;

    /// <summary>The built-in themes, then the custom ones from the file.</summary>
    public IReadOnlyList<string> Names => settings.Registry.Names;

    /// <summary>The theme this session is using (the --theme flag, else the file, else the default).</summary>
    public string ActiveTheme => activeTheme;

    public BackgroundMode Background => settings.Background;

    /// <summary>Saves <paramref name="name"/> as the theme for the next start. The file's comments are kept.</summary>
    /// <exception cref="ArgumentException">The name is not one of <see cref="Names"/>.</exception>
    /// <exception cref="InvalidDataException">The file exists but is not valid JSON; it is left untouched.</exception>
    public void Save(string name)
    {
        if (!settings.Registry.Contains(name)) throw new ArgumentException($"unknown theme '{name}'", nameof(name));
        SettingsFile.SaveTheme(path, name);
    }
}
