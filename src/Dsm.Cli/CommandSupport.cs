using System.CommandLine;
using System.Xml;

namespace Dsm.Cli;

/// <summary>Options and plumbing shared by the command files.</summary>
internal static class CommandSupport
{
    public static Option<string?> ProjectOption() =>
        new("--project", "-p") { Description = "A .csproj or a folder (default: the current folder)" };

    public static Option<bool> YesOption() =>
        new("--yes", "-y") { Description = "Answer questions with yes (needed when there is no terminal)" };

    /// <summary>
    /// Runs a command's body and turns our two failure types into exit codes (2 usage, 1 failed) with a message on Err.
    /// <paramref name="displayName"/> is what the message calls the command, e.g. "export azure".
    /// </summary>
    public static void Bind(Command command, CommandContext ctx, Func<ParseResult, int> body, string? displayName = null) =>
        command.SetAction(r => Guard(displayName ?? command.Name, ctx, () => body(r)));

    static int Guard(string name, CommandContext ctx, Func<int> body)
    {
        try
        {
            return body();
        }
        catch (UsageException e)
        {
            ctx.Err.WriteLine($"dsm {name}: {e.Message}");
            return 2;
        }
        catch (CommandFailed e)
        {
            ctx.Err.WriteLine($"dsm {name}: {e.Message}");
            return 1;
        }
        catch (InvalidDataException e)
        {
            ctx.Err.WriteLine($"dsm {name}: cannot read secrets.json: {e.Message}");
            return 1;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or XmlException)
        {
            ctx.Err.WriteLine($"dsm {name}: {e.Message}");
            return 1;
        }
    }
}
