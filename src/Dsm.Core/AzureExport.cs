using System.Text.Json.Nodes;

namespace Dsm.Core;

public enum AzureTarget { Linux, Windows }

/// <param name="Json">Text to paste into App Service > Environment variables > Advanced edit.</param>
/// <param name="Skipped">Secrets that could not be exported, with the reason.</param>
/// <param name="Warnings">Exported, but worth a look.</param>
public sealed record AzureExportResult(string Json, int Count, List<string> Skipped, List<string> Warnings);

/// <summary>Converts a secrets document into Azure App Service app settings (the Advanced edit JSON array).</summary>
public static class AzureExport
{
    // Per Microsoft's "Things You Should Know: Web Apps and Linux" (2019). Not stated in the current app-settings docs, so it may change.
    public const int LinuxMaxNameLength = 64;

    // Names with special meaning to App Service (platform settings, and the connection-string prefixes).
    static readonly string[] ReservedPrefixes =
        ["WEBSITE_", "APPSETTING_", "CUSTOMCONNSTR_", "SQLCONNSTR_", "MYSQLCONNSTR_", "SQLAZURECONNSTR_", "POSTGRESQLCONNSTR_"];

    public static AzureExportResult Build(SecretsDocument doc, AzureTarget target, bool slotSetting)
    {
        var skipped = new List<string>();
        var warnings = new List<string>();
        var taken = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); // final name -> secret it came from
        var items = new JsonArray();

        foreach (var (key, value) in doc.Flat())
        {
            if (doc.IsContainer(key)) { skipped.Add($"{key}: an empty {value} has no environment-variable form"); continue; }

            var name = target == AzureTarget.Linux ? LinuxName(key, warnings, skipped) : WindowsName(key, warnings, skipped);
            if (name is null) continue;

            if (taken.TryGetValue(name, out var first)) { skipped.Add($"{key}: becomes '{name}', the same name as '{first}' (names are case-insensitive)"); continue; }
            taken[name] = key;

            if (ReservedPrefixes.FirstOrDefault(p => name.StartsWith(p, StringComparison.OrdinalIgnoreCase)) is { } prefix)
                warnings.Add($"{name}: '{prefix}' names have a special meaning to Azure App Service");

            // Cast to JsonNode: the JsonObject overload is the generic Add<T>, which is not trim/AOT-safe.
            items.Add((JsonNode)new JsonObject { ["name"] = name, ["value"] = value, ["slotSetting"] = slotSetting });
        }
        return new(items.Count == 0 ? "[]" : SecretsDocument.Pretty(items), items.Count, skipped, warnings);
    }

    static string? LinuxName(string key, List<string> warnings, List<string> skipped)
    {
        var name = key.Replace(":", "__");
        if (name.Contains('.'))
        {
            name = name.Replace('.', '_');
            warnings.Add($"{key}: Linux turns '.' into '_', so it is exported as '{name}'");
        }
        if (name.FirstOrDefault(c => !(char.IsAsciiLetterOrDigit(c) || c == '_')) is var bad && bad != '\0')
        {
            skipped.Add($"{key}: '{bad}' cannot be in a Linux environment variable name");
            return null;
        }
        if (char.IsAsciiDigit(name[0])) { skipped.Add($"{key}: a Linux name cannot start with a digit"); return null; }
        if (name.Length > LinuxMaxNameLength) { skipped.Add($"{key}: '{name}' is {name.Length} characters, Linux names are limited to {LinuxMaxNameLength}"); return null; }
        return name;
    }

    static string? WindowsName(string key, List<string> warnings, List<string> skipped)
    {
        if (key.FirstOrDefault(c => !(char.IsAsciiLetterOrDigit(c) || c is '_' or '.' or ':' or '-')) is var bad && bad != '\0')
        {
            skipped.Add($"{key}: '{bad}' is not allowed in an app setting name");
            return null;
        }
        if (key.Contains('-')) warnings.Add($"{key}: some Azure pages reject '-' in app setting names; check it pastes cleanly");
        return key;
    }
}
