using Dsm.Core;

namespace Dsm.Cli;

/// <summary>Finds the project a command works on, and its secrets file.</summary>
internal static class ProjectResolver
{
    /// <param name="projectOption">The -p value: a project file or a folder. Null = the current folder.</param>
    public static ProjectInfo Resolve(string? projectOption, CommandContext ctx)
    {
        var target = Path.GetFullPath(projectOption ?? ".", ctx.Cwd);
        if (File.Exists(target))
        {
            if (Path.GetExtension(target).ToLowerInvariant() is not (".csproj" or ".fsproj" or ".vbproj"))
                throw new CommandFailed($"'{target}' is not a project file");
            return ProjectDiscovery.FromProjectFile(target);
        }
        if (!Directory.Exists(target)) throw new CommandFailed($"'{target}' does not exist");

        var (projects, warnings) = ProjectDiscovery.Discover(target);
        foreach (var w in warnings) ctx.Err.WriteLine("warning: " + w);
        return projects.Count switch
        {
            1 => projects[0],
            0 => throw new CommandFailed($"no project found in '{target}'"),
            _ => throw new CommandFailed($"{projects.Count} projects found ({string.Join(", ", projects.Select(p => p.Name))}); choose one with -p <path to a .csproj>"),
        };
    }

    public static string SecretsPath(ProjectInfo project, CommandContext ctx) =>
        SecretsDocument.PathFor(project.UserSecretsId!, ctx.SecretsRoot);

    /// <summary>For commands that only read or edit: the project must already have a UserSecretsId.</summary>
    public static ProjectInfo RequireId(ProjectInfo project) =>
        project.UserSecretsId is { Length: > 0 }
            ? project
            : throw new CommandFailed($"{project.Name} has no UserSecretsId. Run: dsm init -p \"{project.CsprojPath}\"");

    /// <summary>For commands that create: add a UserSecretsId when missing, after asking (or with --yes).</summary>
    public static ProjectInfo EnsureId(ProjectInfo project, CommandContext ctx, bool yes, bool canAsk)
    {
        if (project.UserSecretsId is { Length: > 0 }) return project;
        var ok = yes || (canAsk && ctx.Ask($"{project.Name} has no UserSecretsId. Add one to {Path.GetFileName(project.CsprojPath)}?"));
        if (!ok) throw new CommandFailed($"{project.Name} has no UserSecretsId. Run 'dsm init' first, or pass --yes to create one");
        var id = Guid.NewGuid().ToString();
        ProjectDiscovery.SetUserSecretsId(project.CsprojPath, id);
        return project with { UserSecretsId = id };
    }
}
