using System.CommandLine;
using Dsm;
using Dsm.Cli;
using Dsm.Themes;

var ctx = new CommandContext { Interactive = !Console.IsInputRedirected && !Console.IsErrorRedirected };
var root = CliHost.CreateRoot(
    "dsm - manage .NET user-secrets.\n" +
    "  dsm [folder]   open the terminal UI for a folder with a .sln/.slnx/.csproj (default: the current folder)\n" +
    "  dsm <command>  run without the UI, for scripts", ctx);

// With no command, dsm opens the UI. The folder is hidden from the generated help: it is described above, and otherwise
// it would show up in every command's usage line ("dsm [<folder>] set ...").
var folder = new Argument<string?>("folder") { Arity = ArgumentArity.ZeroOrOne, Hidden = true };
// No fixed default here: with no flag, the theme in settings.json is used, else the built-in default.
var theme = new Option<string?>("--theme")
{
    Description = $"Colours: {string.Join(", ", ThemeCatalog.Names)}, or a theme from settings.json (default: the settings.json choice, else {ThemeCatalog.Default})",
};
var noMask = new Option<bool>("--no-mask") { Description = "Start with the values visible" };
var mask = new Option<bool>("--mask") { Description = "Start with the values hidden (the default; --no-mask wins)" };

root.Arguments.Add(folder);
root.Options.Add(theme);
root.Options.Add(noMask);
root.Options.Add(mask);
root.SetAction(r => TuiHost.Run(r.GetValue(folder), r.GetValue(theme), mask: !r.GetValue(noMask)));

return CliHost.Run(root, args, ctx);
