using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Dsm.Themes;

/// <summary>
/// What settings.json says about themes. Parsing never throws: anything wrong becomes a warning and that part falls back
/// to the default, so a typo in the file can never stop dsm from starting.
/// </summary>
public sealed record ThemeSettings(
    string? Theme,
    BackgroundMode Background,
    IReadOnlyDictionary<string, ThemeDefinition> CustomThemes,
    IReadOnlyList<string> Warnings)
{
    static readonly string[] Slots = ["background", "text", "subtle", "muted", "field", "accent", "selection", "hotkey", "error"];

    public static ThemeSettings Defaults { get; } = new(null, BackgroundMode.Terminal, new Dictionary<string, ThemeDefinition>(), []);

    public ThemeRegistry Registry => new(CustomThemes);

    /// <summary>
    /// The theme to use: the command-line flag, else settings.json, else the default. A theme named in settings.json that
    /// does not exist is a warning and falls back to the default. An unknown flag value is returned as is, for the caller to reject.
    /// </summary>
    public (string Name, IReadOnlyList<string> Warnings) Effective(string? fromCommandLine)
    {
        if (fromCommandLine is not null) return (fromCommandLine, Warnings);
        if (Theme is null) return (ThemeCatalog.Default, Warnings);
        if (Registry.Contains(Theme)) return (Theme, Warnings);
        return (ThemeCatalog.Default,
            [.. Warnings, $"theme '{Theme}' does not exist (built in: {string.Join(", ", ThemeCatalog.Names)}, or define it under \"themes\"); using {ThemeCatalog.Default}"]);
    }

    public static ThemeSettings Parse(string json)
    {
        JsonNode? root;
        try
        {
            root = JsonNode.Parse(string.IsNullOrWhiteSpace(json) ? "{}" : json, null,
                new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        }
        catch (Exception e) when (e is JsonException or ArgumentException)
        {
            return Defaults with { Warnings = [$"not valid JSON ({e.Message}); using the defaults"] };
        }
        if (root is not JsonObject obj) return Defaults with { Warnings = ["must be a JSON object; using the defaults"] };

        var warnings = new List<string>();

        string? theme = null;
        if (obj["theme"] is { } themeNode)
        {
            if (AsString(themeNode) is { Length: > 0 } name) theme = name;
            else warnings.Add("\"theme\" must be a theme name; ignored");
        }

        var background = BackgroundMode.Terminal;
        if (obj["background"] is { } backgroundNode)
        {
            switch (AsString(backgroundNode)?.ToLowerInvariant())
            {
                case "terminal": break;
                case "theme": background = BackgroundMode.Theme; break;
                default: warnings.Add("\"background\" must be \"terminal\" or \"theme\"; using \"terminal\""); break;
            }
        }

        var custom = new Dictionary<string, ThemeDefinition>();
        if (obj["themes"] is { } themesNode)
        {
            if (themesNode is not JsonObject themes) warnings.Add("\"themes\" must be an object; ignored");
            else
                foreach (var (name, node) in themes)
                    if (ParseCustomTheme(name, node, warnings) is { } definition) custom[name] = definition;
        }

        return new(theme, background, custom, warnings);
    }

    static ThemeDefinition? ParseCustomTheme(string name, JsonNode? node, List<string> warnings)
    {
        var at = $"themes.{name}";
        if (name.Length == 0 || ThemeCatalog.Names.Contains(name))
        {
            warnings.Add($"{at}: the name is empty or already a built-in theme; ignored");
            return null;
        }
        if (node is not JsonObject definition)
        {
            warnings.Add($"{at}: must be an object; ignored");
            return null;
        }

        ThemeDefinition? baseTheme = null;
        if (definition["extends"] is { } extendsNode)
        {
            var baseName = AsString(extendsNode);
            baseTheme = ThemeCatalog.Palettes.FirstOrDefault(p => p.Name == baseName);
            if (baseTheme is null)
            {
                warnings.Add($"{at}.extends: '{baseName}' is not a palette theme (one of {string.Join(", ", ThemeCatalog.Palettes.Select(p => p.Name))}); theme ignored");
                return null;
            }
        }

        var given = new Dictionary<string, int>();
        if (definition["colors"] is { } colorsNode)
        {
            if (colorsNode is not JsonObject colors)
            {
                warnings.Add($"{at}.colors: must be an object; theme ignored");
                return null;
            }
            foreach (var (slot, value) in colors)
            {
                if (!Slots.Contains(slot))
                {
                    warnings.Add($"{at}.colors.{slot}: not a colour of a theme (use {string.Join(", ", Slots)}); ignored");
                    continue;
                }
                if (!TryParseHex(AsString(value), out var rgb))
                {
                    warnings.Add($"{at}.colors.{slot}: '{AsString(value) ?? value?.ToJsonString()}' is not #rrggbb; theme ignored");
                    return null;
                }
                given[slot] = rgb;
            }
        }

        var b = baseTheme?.Colors;
        int?[] values =
        [
            Pick("background", b?.Background), Pick("text", b?.Text), Pick("subtle", b?.Subtle), Pick("muted", b?.Muted),
            Pick("field", b?.Field), Pick("accent", b?.Accent), Pick("selection", b?.Selection), Pick("hotkey", b?.Hotkey),
            Pick("error", b?.Error),
        ];
        if (values.Any(v => v is null))
        {
            var missing = Slots.Where((_, i) => values[i] is null);
            warnings.Add($"{at}: missing {string.Join(", ", missing)}; give all nine colours, or start from a built-in theme with \"extends\"; theme ignored");
            return null;
        }
        return new ThemeDefinition(name, baseTheme?.Dark ?? true,
            new ThemePalette(values[0]!.Value, values[1]!.Value, values[2]!.Value, values[3]!.Value, values[4]!.Value,
                values[5]!.Value, values[6]!.Value, values[7]!.Value, values[8]!.Value));

        int? Pick(string slot, int? fromBase) => given.TryGetValue(slot, out var rgb) ? rgb : fromBase;
    }

    static string? AsString(JsonNode? node) => node is JsonValue v && v.TryGetValue<string>(out var s) ? s : null;

    // "#rrggbb" (the # is optional).
    static bool TryParseHex(string? text, out int rgb)
    {
        rgb = 0;
        var digits = text?.TrimStart('#');
        return digits is { Length: 6 } && int.TryParse(digits, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out rgb);
    }
}
