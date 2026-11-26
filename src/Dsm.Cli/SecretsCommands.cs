using System.CommandLine;
using System.CommandLine.Parsing;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Xml;
using Dsm.Core;

namespace Dsm.Cli;

/// <summary>
/// The script commands, shaped like `dotnet user-secrets`. Data goes to Out, messages to Err.
/// Exit codes: 0 ok, 1 not found or failed, 2 wrong usage. Edits use the same comment-preserving, verified
/// code path as the TUI. Questions are only asked when a person can answer; otherwise --yes is required.
/// </summary>
public static class SecretsCommands
{
    public static void AddTo(RootCommand root, CommandContext ctx)
    {
        var project = new Option<string?>("--project", "-p") { Description = "A .csproj or a folder (default: the current folder)" };
        var yes = new Option<bool>("--yes", "-y") { Description = "Answer questions with yes (needed when there is no terminal)" };
        var key = new Argument<string>("key") { Description = "The secret key, e.g. Db:Password" };

        var values = new Option<bool>("--values") { Description = "Show the values too" };
        var asJson = new Option<bool>("--json") { Description = "Print JSON: an array of keys, or an object with --values" };
        var list = new Command("list", "List the secret keys (values only with --values)") { project, values, asJson };
        Bind(list, r => List(ctx, r.GetValue(project), r.GetValue(values), r.GetValue(asJson)));

        var get = new Command("get", "Print one value (exit code 1 if it is missing)") { key, project };
        Bind(get, r => Get(ctx, r.GetValue(project), r.GetValue(key)!));

        var value = new Argument<string?>("value") { Description = "The value, or - to read it from stdin", Arity = ArgumentArity.ZeroOrOne };
        var type = new Option<string?>("--type", "-t") { Description = "Type of a new key: text, number, bool, date or datetime" };
        type.AcceptOnlyFromAmong("text", "number", "bool", "date", "datetime", "date-time");
        var json = new Option<string?>("--json") { Description = "Create an object or array from JSON (a new key only); - reads stdin" };
        var set = new Command("set", "Set a value (checked against its type), or create a new one") { key, value, project, type, json, yes };
        Bind(set, r => SetValue(ctx, new SetRequest(
            r.GetValue(project), r.GetValue(key)!, r.GetValue(value), r.GetValue(type), r.GetValue(json), r.GetValue(yes),
            AfterDoubleDash: r.Tokens.Any(t => t.Type == TokenType.DoubleDash))));

        var remove = new Command("remove", "Remove a secret") { key, project };
        remove.Aliases.Add("rm");
        Bind(remove, r => Remove(ctx, r.GetValue(project), r.GetValue(key)!));

        var id = new Option<string?>("--id") { Description = "Use this UserSecretsId instead of a new GUID (to share a secrets store)" };
        var init = new Command("init", "Add a UserSecretsId to the project") { id, project, yes };
        Bind(init, r => Init(ctx, r.GetValue(project), r.GetValue(id), r.GetValue(yes)));

        var path = new Command("path", "Print the secrets.json location") { project };
        Bind(path, r => PathOf(ctx, r.GetValue(project)));

        foreach (var command in new[] { list, get, set, remove, init, path }) root.Subcommands.Add(command);

        // Every body runs through Guard, which turns our two failure types into exit codes.
        void Bind(Command command, Func<ParseResult, int> body) =>
            command.SetAction(r => Guard(command.Name, ctx, () => body(r)));
    }

    static int Guard(string command, CommandContext ctx, Func<int> body)
    {
        try
        {
            return body();
        }
        catch (UsageException e)
        {
            ctx.Err.WriteLine($"dsm {command}: {e.Message}");
            return 2;
        }
        catch (CommandFailed e)
        {
            ctx.Err.WriteLine($"dsm {command}: {e.Message}");
            return 1;
        }
        catch (InvalidDataException e)
        {
            ctx.Err.WriteLine($"dsm {command}: cannot read secrets.json: {e.Message}");
            return 1;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or XmlException)
        {
            ctx.Err.WriteLine($"dsm {command}: {e.Message}");
            return 1;
        }
    }

    static int List(CommandContext ctx, string? projectOption, bool values, bool asJson)
    {
        var project = ProjectResolver.RequireId(ProjectResolver.Resolve(projectOption, ctx));
        var flat = SecretsDocument.Load(ProjectResolver.SecretsPath(project, ctx)).Flat();

        if (asJson)
        {
            JsonNode node;
            if (values)
            {
                var obj = new JsonObject();
                foreach (var (k, v) in flat) obj[k] = JsonValue.Create(v);
                node = obj;
            }
            else
            {
                var arr = new JsonArray();
                foreach (var k in flat.Keys) arr.Add((JsonNode?)JsonValue.Create(k)); // non-generic Add: the generic one is not AOT-safe
                node = arr;
            }
            ctx.Out.WriteLine(SecretsDocument.Pretty(node));
            return 0;
        }

        if (flat.Count == 0) ctx.Err.WriteLine("No secrets configured.");
        foreach (var (k, v) in flat) ctx.Out.WriteLine(values ? $"{k} = {v}" : k);
        return 0;
    }

    static int Get(CommandContext ctx, string? projectOption, string key)
    {
        var project = ProjectResolver.RequireId(ProjectResolver.Resolve(projectOption, ctx));
        if (!SecretsDocument.Load(ProjectResolver.SecretsPath(project, ctx)).Flat().TryGetValue(key, out var value))
            throw new CommandFailed($"'{key}' not found");
        ctx.Out.WriteLine(value);
        return 0;
    }

    sealed record SetRequest(string? Project, string Key, string? Value, string? Type, string? Json, bool Yes, bool AfterDoubleDash);

    static int SetValue(CommandContext ctx, SetRequest request)
    {
        var key = request.Key.Trim();
        var (value, json) = (request.Value, request.Json);
        if (key.Length == 0) throw new UsageException("the key is empty");
        if (json is null && value is null) throw new UsageException("a value is required (use '-' to read it from stdin)");
        if (json is not null && value is not null) throw new UsageException("--json replaces the value argument");
        if (json is not null && request.Type is not null) throw new UsageException("--type and --json cannot be used together");

        // A value that looks like an option is almost always a mistyped flag (--yess); storing it silently would be a bad surprise.
        if (value is not null && LooksLikeOption(value) && !request.AfterDoubleDash)
            throw new UsageException($"'{value}' looks like an option, not a value. To store it anyway put -- before it: dsm set {key} -- {value}");

        var kind = request.Type?.ToLowerInvariant() switch
        {
            null or "text" => ScalarKind.Text,
            "number" => ScalarKind.Number,
            "bool" => ScalarKind.Bool,
            "date" => ScalarKind.Date,
            "datetime" or "date-time" => ScalarKind.DateTime,
            _ => throw new UsageException($"unknown type '{request.Type}'"),
        };

        // A value read from stdin means nobody can be asked a question on it.
        var stdinUsed = value == "-" || json == "-";
        if (value == "-") value = ReadStdin(ctx, trimTrailingNewline: true);
        if (json == "-") json = ReadStdin(ctx, trimTrailingNewline: false);

        var project = ProjectResolver.EnsureId(ProjectResolver.Resolve(request.Project, ctx), ctx, request.Yes, canAsk: !stdinUsed);
        var path = ProjectResolver.SecretsPath(project, ctx);
        var doc = SecretsDocument.Load(path);

        if (doc.Flat().ContainsKey(key))
        {
            if (request.Type is not null || json is not null)
                throw new CommandFailed($"'{key}' already exists as {TypedValue.Describe(doc.KindOf(key))}; --type and --json only apply to new keys. To change its type run 'dsm remove' first");
            if (!doc.TryEdit(key, value!, out var editError)) throw new CommandFailed(editError);
        }
        else
        {
            if (doc.Exists(key)) throw new CommandFailed($"'{key}' is a section, not a value; set a key inside it, e.g. {key}:Name");
            JsonNode node;
            if (json is not null)
            {
                try { node = JsonNode.Parse(json) ?? throw new CommandFailed("null is not supported; use a text value"); }
                catch (JsonException e) { throw new CommandFailed("invalid JSON: " + e.Message); }
            }
            else if (!TypedValue.TryParse(kind, value!, out node, out var parseError)) throw new CommandFailed(parseError);

            try { doc.SetNode(key, node); }
            catch (InvalidOperationException e) { throw new CommandFailed(e.Message); }
        }
        doc.Save(path);
        return 0;
    }

    static int Remove(CommandContext ctx, string? projectOption, string key)
    {
        var project = ProjectResolver.RequireId(ProjectResolver.Resolve(projectOption, ctx));
        var path = ProjectResolver.SecretsPath(project, ctx);
        var doc = SecretsDocument.Load(path);

        bool removed;
        try { removed = doc.Remove(key); }
        catch (InvalidOperationException e) { throw new CommandFailed(e.Message); }
        if (!removed)
            throw new CommandFailed(doc.Exists(key) ? $"'{key}' is a section; remove its keys one by one" : $"'{key}' not found");
        doc.Save(path);
        return 0;
    }

    static int Init(CommandContext ctx, string? projectOption, string? wantedId, bool yes)
    {
        var project = ProjectResolver.Resolve(projectOption, ctx);

        if (project.UserSecretsId is { Length: > 0 } existing)
        {
            if (wantedId is not null && wantedId != existing)
                throw new CommandFailed($"{project.Name} already has UserSecretsId '{existing}'");
            ctx.Out.WriteLine(existing);
            return 0;
        }

        var id = wantedId ?? Guid.NewGuid().ToString();
        if (id.Length == 0 || id is "." or ".." || id.IndexOfAny([.. Path.GetInvalidFileNameChars(), '/', '\\', ':']) >= 0)
            throw new CommandFailed($"'{id}' cannot be used as a UserSecretsId (it becomes a folder name)");
        if (!yes && !ctx.Ask($"Add UserSecretsId '{id}' to {project.CsprojPath}?"))
            throw new CommandFailed($"this changes {project.CsprojPath}; run it in a terminal to confirm, or pass --yes");

        ProjectDiscovery.SetUserSecretsId(project.CsprojPath, id);
        ctx.Out.WriteLine(id);
        return 0;
    }

    static int PathOf(CommandContext ctx, string? projectOption)
    {
        ctx.Out.WriteLine(ProjectResolver.SecretsPath(ProjectResolver.RequireId(ProjectResolver.Resolve(projectOption, ctx)), ctx));
        return 0;
    }

    // "-5" and "-1.5e3" are numbers; "-" is the stdin marker; "-p", "--yess" and "-dash" are options.
    static bool LooksLikeOption(string text) =>
        text.Length > 1 && text[0] == '-' && !decimal.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out _);

    static string ReadStdin(CommandContext ctx, bool trimTrailingNewline)
    {
        var text = ctx.In.ReadToEnd();
        if (!trimTrailingNewline) return text;
        if (text.EndsWith("\r\n", StringComparison.Ordinal)) return text[..^2];
        return text.EndsWith('\n') ? text[..^1] : text;
    }
}
