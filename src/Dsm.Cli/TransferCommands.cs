using System.CommandLine;
using System.Text;
using Dsm.Core;

namespace Dsm.Cli;

/// <summary>
/// export (env, azure) and import (env): move secrets in and out of other formats. Exported text goes to stdout
/// unless --out is given. Anything skipped or flagged in an Azure export is shown on Err and needs a yes (or --yes).
/// </summary>
public static class TransferCommands
{
    public static void AddTo(RootCommand root, CommandContext ctx)
    {
        var project = CommandSupport.ProjectOption();
        var yes = CommandSupport.YesOption();
        var outFile = new Option<string?>("--out", "-o") { Description = "Write to this file instead of stdout (it holds secrets in plain text)" };

        var exportEnv = new Command("env", "Export as a .env file (a:b becomes a__b)") { project, outFile, yes };
        CommandSupport.Bind(exportEnv, ctx, r => ExportEnv(ctx, r.GetValue(project), r.GetValue(outFile), r.GetValue(yes)), "export env");

        var target = new Option<string>("--target", "-t") { Description = "linux (nested keys use __) or windows (nested keys keep :)", Required = true };
        target.AcceptOnlyFromAmong("linux", "windows");
        var slot = new Option<bool>("--slot") { Description = "Mark every setting as a deployment-slot (sticky) setting" };
        var exportAzure = new Command("azure", "Export as the JSON for App Service > Environment variables > Advanced edit")
            { target, slot, project, outFile, yes };
        CommandSupport.Bind(exportAzure, ctx,
            r => ExportAzure(ctx, r.GetValue(project), r.GetValue(target)!, r.GetValue(slot), r.GetValue(outFile), r.GetValue(yes)),
            "export azure");

        var file = new Argument<string>("file") { Description = "A .env file, or - to read stdin" };
        var importEnv = new Command("env", "Import a .env file (a__b becomes a:b; existing keys are overwritten)") { file, project, yes };
        CommandSupport.Bind(importEnv, ctx, r => ImportEnv(ctx, r.GetValue(project), r.GetValue(file)!, r.GetValue(yes)), "import env");

        root.Subcommands.Add(new Command("export", "Write the secrets in another format") { exportEnv, exportAzure });
        root.Subcommands.Add(new Command("import", "Read secrets from another format") { importEnv });
    }

    static int ExportEnv(CommandContext ctx, string? projectOption, string? outPath, bool yes)
    {
        Emit(ctx, EnvFormat.Export(LoadDocument(ctx, projectOption).Flat()), outPath, yes);
        return 0;
    }

    static int ExportAzure(CommandContext ctx, string? projectOption, string target, bool slot, string? outPath, bool yes)
    {
        var result = AzureExport.Build(LoadDocument(ctx, projectOption), target == "linux" ? AzureTarget.Linux : AzureTarget.Windows, slot);
        foreach (var skipped in result.Skipped) ctx.Err.WriteLine("SKIPPED  " + skipped);
        foreach (var warning in result.Warnings) ctx.Err.WriteLine("WARNING  " + warning);

        if (result.Skipped.Count + result.Warnings.Count > 0 && !yes
            && !ctx.Ask($"Continue with the {result.Count} valid setting(s)? Skipped ones are left out."))
            throw new CommandFailed(ctx.Interactive
                ? "cancelled"
                : "some names were skipped or flagged (see above); check them, then pass --yes to continue");

        Emit(ctx, result.Json + Environment.NewLine, outPath, yes);
        return 0;
    }

    static int ImportEnv(CommandContext ctx, string? projectOption, string file, bool yes)
    {
        var text = file == "-" ? ctx.In.ReadToEnd() : File.ReadAllText(Path.GetFullPath(file, ctx.Cwd));
        var entries = EnvFormat.Import(text);
        if (entries.Count == 0) throw new CommandFailed("no KEY=value lines found");

        // Reading the file from stdin means nobody can be asked about a missing UserSecretsId.
        var project = ProjectResolver.EnsureId(ProjectResolver.Resolve(projectOption, ctx), ctx, yes, canAsk: file != "-");
        var path = ProjectResolver.SecretsPath(project, ctx);
        var doc = SecretsDocument.Load(path);
        try
        {
            foreach (var (key, value) in entries) doc.Set(key, value);
        }
        catch (InvalidOperationException e)
        {
            throw new CommandFailed(e.Message); // nothing was saved yet
        }
        doc.Save(path);
        ctx.Err.WriteLine($"Imported {entries.Count} secret(s).");
        return 0;
    }

    static SecretsDocument LoadDocument(CommandContext ctx, string? projectOption)
    {
        var project = ProjectResolver.RequireId(ProjectResolver.Resolve(projectOption, ctx));
        return SecretsDocument.Load(ProjectResolver.SecretsPath(project, ctx));
    }

    static void Emit(CommandContext ctx, string text, string? outPath, bool yes)
    {
        if (outPath is null)
        {
            ctx.Out.Write(text);
            return;
        }

        var full = Path.GetFullPath(outPath, ctx.Cwd);
        if (File.Exists(full) && !yes && !ctx.Ask($"{full} exists. Overwrite it?"))
            throw new CommandFailed($"{full} already exists; pass --yes to overwrite it");

        // The file holds secrets in plain text: where the system has Unix permissions, create it readable by its owner only.
        var options = new FileStreamOptions { Mode = FileMode.Create, Access = FileAccess.Write };
        if (!OperatingSystem.IsWindows()) options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        using var stream = new FileStream(full, options);
        using var writer = new StreamWriter(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        writer.Write(text);
        ctx.Err.WriteLine($"Wrote {full}");
    }
}
