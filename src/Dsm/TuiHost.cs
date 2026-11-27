using Dsm.Core;
using Dsm.Themes;
using Terminal.Gui.App;

namespace Dsm;

/// <summary>Starts the terminal UI (what `dsm` does when no command is given).</summary>
static class TuiHost
{
    /// <param name="themeFromCommandLine">The --theme flag; null when it was not given (settings.json decides).</param>
    public static int Run(string? folder, string? themeFromCommandLine, bool mask)
    {
        var dir = folder ?? Directory.GetCurrentDirectory();
        if (!Directory.Exists(dir)) { Console.Error.WriteLine($"Directory not found: {dir}"); return 1; }

        // A broken settings.json never stops dsm: its problems become warnings on the status line.
        var settingsPath = SettingsFile.DefaultPath();
        var settings = SettingsFile.Load(settingsPath);
        var registry = settings.Registry;
        var (themeName, settingsWarnings) = settings.Effective(themeFromCommandLine);
        if (!registry.Contains(themeName))
        {
            Console.Error.WriteLine($"Unknown theme '{themeName}'. Available: {string.Join(", ", registry.Names)}");
            return 2;
        }

        var (projects, warnings) = ProjectDiscovery.Discover(Path.GetFullPath(dir));
        if (projects.Count == 0) { Console.Error.WriteLine("No .sln/.slnx/.csproj found in " + dir); return 1; }
        warnings.AddRange(settingsWarnings.Select(w => "settings.json: " + w));

        using var app = Application.Create();
        app.Init();
        var syntax = ThemeApplier.Apply(app, registry, themeName, settings.Background);
        Dialogs.UseCenteredButtons();
        using var win = new MainWindow(app, projects, warnings, mask, new ThemeSettingsStore(settingsPath, settings, themeName), syntax);
        app.Run(win);
        return 0;
    }
}
