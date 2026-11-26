using System.Text.Json.Nodes;
using Dsm.Core;

namespace Dsm;

/// <summary>Guided, validated construction of a JSON value: scalars, objects (nesting), arrays of any type.</summary>
public sealed class TypedBuilder(Dialogs ui)
{
    // Indexes 0-4 map straight onto ScalarKind (Text, Number, Bool, Date, DateTime).
    public static readonly string[] ScalarNames = ["Text", "Number", "True / false", "Date  (yyyy-MM-dd)", "Date-time  (ISO 8601)"];
    static readonly string[] AllTypes = [.. ScalarNames, "Object  (named properties)", "Array  (list of items)"];
    const int ObjectType = 5;

    /// <summary>Ask for a type, then build the value. Null = the user cancelled anywhere.</summary>
    public JsonNode? Build(string label)
    {
        var t = ui.Choose($"Type of '{label}'", AllTypes);
        return t is null ? null : BuildOfType(label, t.Value);
    }

    public JsonNode? ReadScalar(string label, ScalarKind kind, string initial = "")
    {
        var text = initial;
        while (true)
        {
            var v = ui.Prompt(label, $"Value - {TypedValue.Describe(kind)}:", text);
            if (v is null) return null;
            if (TypedValue.TryParse(kind, v, out var node, out var error)) return node;
            ui.Error("Invalid value", error);
            text = v;
        }
    }

    JsonNode? BuildOfType(string label, int type) => type switch
    {
        < ObjectType => ReadScalar($"'{label}' ({ScalarNames[type]})", (ScalarKind)type),
        ObjectType => BuildObject(label),
        _ => BuildArray(label),
    };

    JsonNode? BuildObject(string label)
    {
        var obj = new JsonObject();
        while (true)
        {
            var name = ui.Prompt($"'{label}' (object)", obj.Count == 0 ? "First property name (leave empty for an empty object):" : "Next property name (leave empty to finish):", "");
            if (name is null) return null;
            name = name.Trim();
            if (name.Length == 0) return obj;
            if (name.Contains(':')) { ui.Error("Invalid name", "':' separates sections. Add a nested object instead."); continue; }
            if (obj.ContainsKey(name)) { ui.Error("Duplicate property", $"'{name}' is already in this object."); continue; }
            var value = Build($"{label}:{name}");
            if (value is null) return null;
            obj[name] = value;
        }
    }

    JsonNode? BuildArray(string label)
    {
        var type = ui.Choose($"Type of the items in '{label}'", AllTypes);
        if (type is null) return null;
        var arr = new JsonArray();

        if (type < ObjectType)
        {
            var kind = (ScalarKind)type.Value;
            var text = "";
            while (true)
            {
                var raw = ui.Prompt($"'{label}' (array of {ScalarNames[type.Value].Split("  ")[0].ToLowerInvariant()})",
                    $"One item per line - {TypedValue.Describe(kind)}. Blank lines are skipped:", text, multiline: true);
                if (raw is null) return null;
                var lines = raw.Split('\n').Select(l => l.TrimEnd('\r')).ToList();
                var items = new JsonArray();
                var errors = new List<string>();
                for (var i = 0; i < lines.Count; i++)
                {
                    if (lines[i].Trim().Length == 0) continue;
                    if (TypedValue.TryParse(kind, lines[i], out var node, out var error)) items.Add(node);
                    else errors.Add($"line {i + 1}: {error}");
                }
                if (errors.Count == 0) return items;
                ui.Error("Fix these lines", string.Join("\n", errors.Take(8)) + (errors.Count > 8 ? $"\n...and {errors.Count - 8} more" : ""));
                text = raw;
            }
        }

        do
        {
            var item = BuildOfType($"{label}[{arr.Count}]", type.Value);
            if (item is null) return null;
            arr.Add(item);
        } while (ui.Confirm($"'{label}'", $"{arr.Count} item(s) so far. Add another?"));
        return arr;
    }
}
