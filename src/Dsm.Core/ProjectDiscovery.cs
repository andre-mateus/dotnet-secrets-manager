using System.Text;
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

    /// <summary>
    /// Add a UserSecretsId with one small text edit, so the rest of the project file stays byte for byte as it was:
    /// no XML declaration or byte-order mark appears, and indentation and line endings are kept.
    /// </summary>
    /// <exception cref="InvalidOperationException">The project already has an id.</exception>
    public static void SetUserSecretsId(string csprojPath, string id)
    {
        var bytes = File.ReadAllBytes(csprojPath);
        // shortcut: only UTF-8 project files (with or without a BOM); UTF-16 ones are refused rather than rewritten, upgrade if one turns up.
        if (bytes.Length >= 2 && (bytes[0], bytes[1]) is (0xFF, 0xFE) or (0xFE, 0xFF))
            throw new InvalidDataException($"{csprojPath} is not UTF-8; add <UserSecretsId> by hand.");
        var bom = bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF;
        var text = new UTF8Encoding(false).GetString(bytes, bom ? 3 : 0, bytes.Length - (bom ? 3 : 0));

        if (XDocument.Parse(text).Descendants("UserSecretsId").Any())
            throw new InvalidOperationException("Project already has a UserSecretsId");

        var patched = InsertUserSecretsId(text, id);
        if (XDocument.Parse(patched).Descendants("UserSecretsId").SingleOrDefault()?.Value != id)
            throw new InvalidDataException($"Could not add <UserSecretsId> to {csprojPath} safely; add it by hand.");
        File.WriteAllText(csprojPath, patched, new UTF8Encoding(bom));
    }

    static string InsertUserSecretsId(string text, string id)
    {
        var nl = text.Contains("\r\n") ? "\r\n" : "\n";
        var element = $"<UserSecretsId>{id}</UserSecretsId>";

        // The first PropertyGroup that has no attributes (no Condition): self-closed or with content.
        var open = Regex.Match(text, @"<PropertyGroup\s*(/>|>)");
        if (open.Success)
        {
            var (groupIndent, groupOnOwnLine) = Line(text, open.Index);
            if (open.Groups[1].Value == "/>")
                return !groupOnOwnLine
                    ? text[..open.Index] + $"<PropertyGroup>{element}</PropertyGroup>" + text[(open.Index + open.Length)..]
                    : text[..open.Index] + $"<PropertyGroup>{nl}{groupIndent}  {element}{nl}{groupIndent}</PropertyGroup>" + text[(open.Index + open.Length)..];

            var bodyStart = open.Index + open.Length;
            var close = text.IndexOf("</PropertyGroup>", bodyStart, StringComparison.Ordinal);
            var body = text[bodyStart..close];
            var last = body.TrimEnd().Length; // end of the last child, inside the body
            if (!body.Contains('\n')) return text[..(bodyStart + last)] + element + text[(bodyStart + last)..];
            // Indent like the last child, or one level in from the group when it is empty.
            var childIndent = last > 0 ? Line(body, last - 1).Indent : groupIndent + "  ";
            return text[..(bodyStart + last)] + $"{nl}{childIndent}{element}" + text[(bodyStart + last)..];
        }

        // No usable PropertyGroup: add one right after the opening <Project ...> tag.
        var project = Regex.Match(text, @"<Project(\s[^>]*)?(?<!/)>");
        if (!project.Success) throw new InvalidDataException("The project file has no <Project> element to add a property group to.");
        var at = project.Index + project.Length;
        var tail = text[at..];
        var group = $"{nl}  <PropertyGroup>{nl}    {element}{nl}  </PropertyGroup>";
        return text[..at] + group + (Regex.IsMatch(tail, @"^[ \t]*\r?\n") ? "" : nl) + tail;
    }

    /// <summary>The leading whitespace of the line that holds <paramref name="index"/>, and whether only whitespace comes before it on that line.</summary>
    static (string Indent, bool OnOwnLine) Line(string text, int index)
    {
        var lineStart = index == 0 ? 0 : text.LastIndexOf('\n', index - 1) + 1;
        var before = text[lineStart..index];
        return (new string(before.TakeWhile(c => c is ' ' or '\t').ToArray()), before.Trim(' ', '\t').Length == 0);
    }
}
