using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Dsm.Core;

public enum ScalarKind { Text, Number, Bool, Date, DateTime }

public static partial class TypedValue
{
    public static string Describe(ScalarKind kind) => kind switch
    {
        ScalarKind.Number => "number (e.g. 42 or 1.5)",
        ScalarKind.Bool => "true or false",
        ScalarKind.Date => "date (yyyy-MM-dd)",
        ScalarKind.DateTime => "date-time (e.g. 2026-11-26T10:30:00Z)",
        _ => "text",
    };

    public static bool TryParse(ScalarKind kind, string text, out JsonNode node, out string error)
    {
        node = null!;
        error = "";
        var t = text.Trim();
        switch (kind)
        {
            case ScalarKind.Text:
                node = JsonValue.Create(text);
                return true;
            case ScalarKind.Number:
                // Parse as JSON so only valid JSON numbers pass (no NaN, no "1,5") and the written text is kept as typed.
                if (t.Length > 0 && TryParseJson(t) is JsonValue n && n.GetValueKind() == JsonValueKind.Number) { node = n; return true; }
                break;
            case ScalarKind.Bool:
                if (bool.TryParse(t, out var b)) { node = JsonValue.Create(b); return true; }
                break;
            case ScalarKind.Date:
                if (DateOnly.TryParseExact(t, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _)) { node = JsonValue.Create(t); return true; }
                break;
            case ScalarKind.DateTime:
                if (IsoDateTime().IsMatch(t) && DateTimeOffset.TryParse(t, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out _)) { node = JsonValue.Create(t); return true; }
                break;
        }
        error = $"'{text}' is not a valid {Describe(kind)}";
        return false;
    }

    // Number/Bool follow the JSON value; strings are Text (dates are only inferred from array siblings, see SecretsDocument.KindOf).
    public static ScalarKind InferScalar(JsonNode? node) => node is JsonValue v ? v.GetValueKind() switch
    {
        JsonValueKind.Number => ScalarKind.Number,
        JsonValueKind.True or JsonValueKind.False => ScalarKind.Bool,
        _ => ScalarKind.Text,
    } : ScalarKind.Text;

    public static bool LooksLike(ScalarKind kind, JsonNode? node) =>
        node is JsonValue v && v.GetValueKind() == JsonValueKind.String && TryParse(kind, v.GetValue<string>(), out _, out _);

    static JsonNode? TryParseJson(string s)
    {
        try { return JsonNode.Parse(s); }
        catch (JsonException) { return null; }
    }

    [GeneratedRegex(@"^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}(:\d{2}(\.\d+)?)?(Z|[+-]\d{2}:\d{2})?$")]
    private static partial Regex IsoDateTime();
}
