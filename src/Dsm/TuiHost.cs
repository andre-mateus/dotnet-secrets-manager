using Dsm.Core;
using Dsm.Themes;
using Terminal.Gui.App;

namespace Dsm;

/// <summary>Starts the terminal UI (what `dsm` does when no command is given).</summary>
static class TuiHost
{
    public static int Run(string? folder, string theme, bool mask)
    {
        var dir = folder ?? Directory.GetCurrentDirectory();
        if (!Directory.Exists(dir)) { Console.Error.WriteLine($"Directory not found: {dir}"); return 1; }

        var (projects, warnings) = ProjectDiscovery.Discover(Path.GetFullPath(dir));
        if (projects.Count == 0) { Console.Error.WriteLine("No .sln/.slnx/.csproj found in " + dir); return 1; }

        using var app = Application.Create();
        app.Init();
        ThemeApplier.Apply(app, theme);
        Dialogs.UseCenteredButtons();
        using var win = new MainWindow(app, projects, warnings, mask);
        app.Run(win);
        return 0;
    }
}
