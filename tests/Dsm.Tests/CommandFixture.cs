using System.Text.Json;
using System.Text.Json.Nodes;
using Dsm.Cli;
using Dsm.Core;

namespace Dsm.Tests;

/// <summary>Temp project folders, a temp secrets store, and a way to run a command line against them.</summary>
public abstract class CommandFixture : IDisposable
{
    protected readonly string Root = Path.Combine(Path.GetTempPath(), "dsm-cmd-" + Guid.NewGuid().ToString("N"));

    protected CommandFixture() => Directory.CreateDirectory(Root);

    public void Dispose()
    {
        try { Directory.Delete(Root, true); } catch (IOException) { }
    }

    protected string Secrets => Path.Combine(Root, "secrets");

    protected string Dir(string name)
    {
        var d = Path.Combine(Root, name);
        Directory.CreateDirectory(d);
        return d;
    }

    // A folder with one project. id = null means no UserSecretsId yet; json seeds its secrets file.
    protected string Project(string name = "App", string? id = "app-id", string? json = null)
    {
        var dir = Dir(name);
        var group = id is null ? "" : $"<UserSecretsId>{id}</UserSecretsId>";
        File.WriteAllText(Path.Combine(dir, name + ".csproj"), $"<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup>{group}</PropertyGroup></Project>");
        if (id is not null && json is not null)
        {
            var file = SecretsDocument.PathFor(id, Secrets);
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllText(file, json);
        }
        return dir;
    }

    protected (int Code, string Out, string Err) Run(string cwd, string stdin, bool interactive, params string[] args)
    {
        var o = new StringWriter();
        var e = new StringWriter();
        var ctx = new CommandContext
        {
            In = new StringReader(stdin), Out = o, Err = e, Interactive = interactive, Cwd = cwd, SecretsRoot = Secrets,
        };
        var code = CliHost.Run(CliHost.CreateRoot("dsm", ctx), args, ctx);
        return (code, o.ToString(), e.ToString());
    }

    protected (int Code, string Out, string Err) Run(string cwd, params string[] args) => Run(cwd, "", false, args);

    protected string SecretsFile(string id = "app-id") => SecretsDocument.PathFor(id, Secrets);

    protected string ReadSecrets(string id = "app-id") => File.ReadAllText(SecretsFile(id));

    protected static string[] Lines(string text) => text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    protected static JsonNode Json(string text) =>
        JsonNode.Parse(text, null, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true })!;
}
