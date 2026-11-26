using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Dsm.Core;

public record ProjectInfo(string Name, string CsprojPath, string? UserSecretsId);

public static class ProjectDiscovery
{
    public static (List<ProjectInfo> Projects, List<string> Warnings) Discover(string dir)
    {
        var warnings = new List<string>();
        var sln = Directory.EnumerateFiles(dir, "*.slnx").Concat(Directory.EnumerateFiles(dir, "*.sln")).FirstOrDefault();
        IEnumerable<string> paths = sln is null
            ? Directory.EnumerateFiles(dir, "*.csproj", SearchOption.AllDirectories)
            : ProjectPathsFromSolution(sln);

        var projects = new List<ProjectInfo>();
        foreach (var p in paths)
        {
            if (!File.Exists(p)) { warnings.Add("Project not found: " + p); continue; }
            try { projects.Add(new ProjectInfo(Path.GetFileNameWithoutExtension(p), p, ReadId(p))); }
            catch (Exception e) { warnings.Add($"Cannot read {p}: {e.Message}"); }
        }
        return (projects, warnings);
    }

    /// <summary>Describe one project file (its UserSecretsId may be null).</summary>
    public static ProjectInfo FromProjectFile(string projectFile) =>
        new(Path.GetFileNameWithoutExtension(projectFile), projectFile, ReadId(projectFile));

    static IEnumerable<string> ProjectPathsFromSolution(string sln)
    {
        var root = Path.GetDirectoryName(sln)!;
        var text = File.ReadAllText(sln);
        IEnumerable<string> rel = sln.EndsWith(".slnx", StringComparison.OrdinalIgnoreCase)
            ? XDocument.Parse(text).Descendants("Project").Select(e => (string?)e.Attribute("Path")).OfType<string>()
            : Regex.Matches(text, "\"([^\"]+\\.csproj)\"").Select(m => m.Groups[1].Value);
        return rel.Where(r => r.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase))
                  .Select(r => Path.GetFullPath(Path.Combine(root, r.Replace('\\', '/'))));
    }

    static string? ReadId(string csproj) =>
        XDocument.Load(csproj).Descendants("UserSecretsId").FirstOrDefault()?.Value.Trim();

    public static void SetUserSecretsId(string csprojPath, string id)
    {
        var doc = XDocument.Load(csprojPath, LoadOptions.PreserveWhitespace);
        if (doc.Descendants("UserSecretsId").Any())
            throw new InvalidOperationException("Project already has a UserSecretsId");
        var group = doc.Root!.Elements("PropertyGroup").FirstOrDefault();
        if (group is null) { group = new XElement("PropertyGroup"); doc.Root.AddFirst(group); }
        group.Add(new XElement("UserSecretsId", id));
        doc.Save(csprojPath);
    }
}
