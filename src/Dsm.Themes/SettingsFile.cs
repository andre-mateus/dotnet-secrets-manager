using Dsm.Core;

namespace Dsm.Themes;

/// <summary>Where settings.json lives, and reading and saving it.</summary>
public static class SettingsFile
{
    public static string DefaultPath() => PathFor(
        OperatingSystem.IsWindows(),
        Environment.GetEnvironmentVariable("XDG_CONFIG_HOME"),
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));

    /// <summary>`$XDG_CONFIG_HOME/dsm/settings.json`, else `~/.config/dsm/settings.json` on macOS and Linux; `%APPDATA%\dsm\settings.json` on Windows.</summary>
    public static string PathFor(bool windows, string? xdgConfigHome, string appData, string home) =>
        windows
            ? Path.Combine(appData, "dsm", "settings.json")
            : Path.Combine(string.IsNullOrEmpty(xdgConfigHome) ? Path.Combine(home, ".config") : xdgConfigHome, "dsm", "settings.json");

    /// <summary>No file means the defaults, without a warning. A file that cannot be read or understood becomes a warning.</summary>
    public static ThemeSettings Load(string path)
    {
        if (!File.Exists(path)) return ThemeSettings.Defaults;
        try
        {
            return ThemeSettings.Parse(File.ReadAllText(path));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return ThemeSettings.Defaults with { Warnings = [$"cannot read the file ({e.Message}); using the defaults"] };
        }
    }

    /// <summary>
    /// Saves the chosen theme, creating the file if needed. Comments and everything else in the file are kept.
    /// A file that is not valid JSON is never overwritten.
    /// </summary>
    /// <exception cref="InvalidDataException">The existing file is not valid JSON.</exception>
    public static void SaveTheme(string path, string theme)
    {
        var document = File.Exists(path) ? SecretsDocument.Load(path) : SecretsDocument.Parse("{}");
        document.Set("theme", theme);
        document.Save(path);
    }
}
