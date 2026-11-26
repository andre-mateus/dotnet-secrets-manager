using System.CommandLine;
using System.CommandLine.Invocation;

namespace Dsm.Cli;

/// <summary>Builds the root command and runs it, so the exe and the tests share one entry point.</summary>
public static class CliHost
{
    /// <summary>A root command that already has the script commands (list, get, set, export, ...). The exe adds its UI options to it.</summary>
    public static RootCommand CreateRoot(string description, CommandContext ctx)
    {
        var root = new RootCommand(description);
        SecretsCommands.AddTo(root, ctx);
        TransferCommands.AddTo(root, ctx);
        return root;
    }

    /// <summary>Runs the command line. Exit code: the command's own, or 2 when the command line itself was wrong (the library says 1).</summary>
    public static int Run(RootCommand root, string[] args, CommandContext ctx)
    {
        var parse = root.Parse(args);
        var code = parse.Invoke(new InvocationConfiguration { Output = ctx.Out, Error = ctx.Err });
        return parse.Action is ParseErrorAction ? 2 : code;
    }
}
