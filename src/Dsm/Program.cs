using Dsm;
using Dsm.Core;
using Terminal.Gui.App;

// Handled first, so they work wherever they appear on the command line.
if (args.Any(a => a is "--help" or "-h")) { Console.WriteLine(Cli.Usage); return 0; }
if (args.Any(a => a is "--version" or "-V")) { Console.WriteLine($"dsm {Cli.Version()}"); return 0; }

var mask = true;
var theme = Theme.Default;
string? dir = null;
for (var i = 0; i < args.Length; i++)
{
    var a = args[i];
    if (a == "--no-mask") mask = false;
    else if (a == "--mask") mask = true;
    else if (a == "--theme" && i + 1 < args.Length) theme = args[++i];
    else if (a.StartsWith("--theme=")) theme = a["--theme=".Length..];
    else if (a.StartsWith("--")) { Console.Error.WriteLine($"Unknown option {a}. Try: dsm --help"); return 1; }
    else dir ??= a;
}
if (!Theme.Names.Contains(theme)) { Console.Error.WriteLine($"Unknown theme '{theme}'. Use: {string.Join(" | ", Theme.Names)}"); return 1; }
dir ??= Directory.GetCurrentDirectory();

if (!Directory.Exists(dir)) { Console.Error.WriteLine($"Directory not found: {dir}"); return 1; }
var (projects, warnings) = ProjectDiscovery.Discover(Path.GetFullPath(dir));
if (projects.Count == 0)
{
    Console.Error.WriteLine("No .sln/.slnx/.csproj found in " + dir);
    return 1;
}

using var app = Application.Create();
app.Init();
Theme.Apply(app, theme);
Dialogs.UseCenteredButtons();
using var win = new MainWindow(app, projects, warnings, mask);
app.Run(win);
return 0;
