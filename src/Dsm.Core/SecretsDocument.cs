using System.Text.Json;
using System.Text.Json.Nodes;

namespace Dsm.Core;

/// <summary>
/// A secrets.json kept as its real text. Keys are shown flat ("A:B") but edits patch only the text they must,
/// so comments, layout, nesting and JSON types survive. Every patch is verified against the same edit applied
/// to the parsed tree before it is accepted; if they disagree nothing changes and an error is thrown.
/// </summary>
public sealed class SecretsDocument
{
    const string Unsafe = "Could not apply this edit without risking changes to the rest of the file, so nothing was changed. Use the raw editor (J) for this change.";

    string _text;
    JsonObject _root;
    JContainer _spans;
    Dictionary<string, string[]> _paths = new();

    SecretsDocument(string text, JsonObject root, JContainer spans)
    {
        _text = text;
        _root = root;
        _spans = spans;
        Reindex();
    }

    public static string PathFor(string id, string? root = null) =>
        Path.Combine(root ?? DefaultRoot(OperatingSystem.IsWindows(),
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)), id, "secrets.json");

    // Same locations as `dotnet user-secrets`: %APPDATA%\Microsoft\UserSecrets on Windows, ~/.microsoft/usersecrets elsewhere.
    public static string DefaultRoot(bool windows, string appData, string home) =>
        windows ? Path.Combine(appData, "Microsoft", "UserSecrets") : Path.Combine(home, ".microsoft", "usersecrets");

    public static SecretsDocument Load(string path) =>
        File.Exists(path) ? Parse(File.ReadAllText(path)) : Parse("{}");

    /// <exception cref="InvalidDataException">Not valid JSON, or not a JSON object.</exception>
    public static SecretsDocument Parse(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) json = "{}";
        var (root, spans) = ParseBoth(json);
        return new(json, root, spans);
    }

    static (JsonObject, JContainer) ParseBoth(string json)
    {
        try
        {
            var node = JsonNode.Parse(json, null, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
            if (node is not JsonObject o) throw new InvalidDataException("secrets.json must be a JSON object");
            return (o, JsoncParser.ParseRoot(json));
        }
        catch (Exception e) when (e is JsonException or ArgumentException or FormatException)
        {
            throw new InvalidDataException("Invalid JSON: " + e.Message, e);
        }
    }

    /// <summary>The exact file text, comments and all.</summary>
    public string ToJson() => _text;

    public void Save(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var tmp = path + ".tmp";
        File.WriteAllText(tmp, _text);
        File.Move(tmp, path, overwrite: true); // never leave a half-written secrets file
    }

    /// <summary>Flat view: every leaf as "A:B:0" -> text.</summary>
    public SortedDictionary<string, string> Flat()
    {
        var result = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var (key, path) in _paths) result[key] = Display(GetAt(_root, path));
        return result;
    }

    // ---- reads -------------------------------------------------------------------------------------------

    public bool Exists(string key) =>
        _paths.ContainsKey(key) || _paths.Keys.Any(k => k.StartsWith(key + ":", StringComparison.Ordinal));

    /// <summary>True for an empty {} / [] shown as a leaf (it has no scalar value to edit).</summary>
    public bool IsContainer(string key) => _paths.TryGetValue(key, out var p) && GetAt(_root, p) is JsonObject or JsonArray;

    /// <summary>The type edits to this value must keep: number/bool from the value, date/date-time from array siblings, else text.</summary>
    public ScalarKind KindOf(string key)
    {
        if (!_paths.TryGetValue(key, out var path)) return ScalarKind.Text;
        var kind = TypedValue.InferScalar(GetAt(_root, path));
        if (kind != ScalarKind.Text) return kind;
        if (GetAt(_root, path[..^1]) is JsonArray arr && arr.Count > 0)
            foreach (var k in new[] { ScalarKind.Date, ScalarKind.DateTime })
                if (arr.All(x => TypedValue.LooksLike(k, x))) return k;
        return ScalarKind.Text;
    }

    /// <summary>True if the selected value is an item of a scalar array, or is an empty array.</summary>
    public bool CanAppend(string selectedKey) => ArrayOf(selectedKey) is { } a && !a.Any(x => x is JsonObject or JsonArray);

    /// <summary>The element type of the array the selected value belongs to; null if empty or mixed.</summary>
    public ScalarKind? ElementKind(string selectedKey)
    {
        if (ArrayOf(selectedKey) is not { Count: > 0 } arr || arr.Any(x => x is JsonObject or JsonArray)) return null;
        var kinds = arr.Select(TypedValue.InferScalar).Distinct().ToList();
        if (kinds.Count != 1) return null;
        if (kinds[0] != ScalarKind.Text) return kinds[0];
        foreach (var k in new[] { ScalarKind.Date, ScalarKind.DateTime })
            if (arr.All(x => TypedValue.LooksLike(k, x))) return k;
        return ScalarKind.Text;
    }

    // ---- edits (all verified by Commit) -----------------------------------------------------------------

    /// <summary>Unvalidated set (used by .env import): replaces an existing leaf, or adds the key.</summary>
    public void Set(string key, string value)
    {
        if (_paths.TryGetValue(key, out var path))
        {
            var old = GetAt(_root, path);
            if (old is JsonObject or JsonArray) throw new InvalidOperationException($"'{key}' is an empty object/array; use the raw editor to replace it.");
            ReplaceValue(path, Typed(value, old));
        }
        else Insert(key, JsonValue.Create(value));
    }

    /// <summary>Add a new (possibly structured) value. Throws if the key or a section of that name exists.</summary>
    public void SetNode(string key, JsonNode node)
    {
        if (Exists(key)) throw new InvalidOperationException($"'{key}' already exists");
        Insert(key, node);
    }

    /// <summary>Validated edit of an existing leaf. Nothing changes if it fails.</summary>
    public bool TryEdit(string key, string text, out string error)
    {
        error = "";
        if (!_paths.TryGetValue(key, out var path)) { error = $"Unknown key '{key}'"; return false; }
        if (GetAt(_root, path) is JsonObject or JsonArray)
        {
            error = "This is an empty object/array. Use '+' to add items, or the raw editor.";
            return false;
        }
        if (!TypedValue.TryParse(KindOf(key), text, out var node, out error)) return false;
        try { ReplaceValue(path, node); }
        catch (InvalidOperationException e) { error = e.Message; return false; }
        return true;
    }

    public bool Remove(string key)
    {
        if (!_paths.TryGetValue(key, out var path)) return false;
        var newText = JsoncEdit.Remove(_text, _spans, path, out var removed);
        var expected = (JsonObject)_root.DeepClone();
        var parent = GetAt(expected, removed[..^1]);
        if (parent is JsonObject o) o.Remove(removed[^1]);
        else if (parent is JsonArray a) a.RemoveAt(int.Parse(removed[^1]));
        Commit(newText, expected);
        return true;
    }

    public void AddItem(string selectedKey, JsonNode node)
    {
        var path = ArrayPathOf(selectedKey) ?? throw new InvalidOperationException("Not an array item");
        var expected = (JsonObject)_root.DeepClone();
        ((JsonArray)GetAt(expected, path)!).Add(node.DeepClone());
        var container = (JContainer?)JsoncEdit.Find(_spans, path) ?? throw new InvalidOperationException(Unsafe);
        Commit(JsoncEdit.Insert(_text, container, Pretty(node)), expected);
    }

    public static string Pretty(JsonNode node)
    {
        using var ms = new MemoryStream();
        using (var w = new Utf8JsonWriter(ms, new JsonWriterOptions { Indented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }))
            node.WriteTo(w);
        return System.Text.Encoding.UTF8.GetString(ms.ToArray());
    }

    void ReplaceValue(string[] path, JsonNode node)
    {
        var span = JsoncEdit.Find(_spans, path) ?? throw new InvalidOperationException(Unsafe);
        var expected = (JsonObject)_root.DeepClone();
        var parent = GetAt(expected, path[..^1]);
        if (parent is JsonObject o) o[path[^1]] = node.DeepClone();
        else if (parent is JsonArray a) a[int.Parse(path[^1])] = node.DeepClone();
        Commit(JsoncEdit.Replace(_text, span, Pretty(node)), expected);
    }

    void Insert(string key, JsonNode node)
    {
        var (parentPath, name, inner) = PlanNew(key, node);
        var expected = (JsonObject)_root.DeepClone();
        var parent = (JsonObject)GetAt(expected, parentPath)!;
        if (parent.ContainsKey(name)) throw new InvalidOperationException($"'{key}' collides with an existing section");
        parent[name] = inner.DeepClone();
        var container = (JContainer?)JsoncEdit.Find(_spans, parentPath) ?? throw new InvalidOperationException(Unsafe);
        Commit(JsoncEdit.Insert(_text, container, $"{Pretty(JsonValue.Create(name))}: {Pretty(inner)}"), expected);
    }

    // Where a new key goes. Nest only if the file already nests (or the section exists); a flat file stays flat, like
    // `dotnet user-secrets` writes it. If a name on the way is already a plain value, fall back to a flat key.
    (string[] Parent, string Name, JsonNode Node) PlanNew(string key, JsonNode node)
    {
        var segs = key.Split(':');
        var nest = segs.Length > 1 && (_root[segs[0]] is JsonObject || _root.Any(p => p.Value is JsonObject));
        if (!nest) return ([], key, node);
        var cur = _root;
        for (var i = 0; i < segs.Length - 1; i++)
        {
            var child = cur[segs[i]];
            if (child is null)
            {
                var chain = node;
                for (var j = segs.Length - 1; j > i; j--) chain = new JsonObject { [segs[j]] = chain };
                return (segs[..i], segs[i], chain);
            }
            if (child is not JsonObject next) return ([], key, node);
            cur = next;
        }
        return (segs[..^1], segs[^1], node);
    }

    // The one place text and tree meet: accept a patch only if it parses to exactly the tree we expect.
    void Commit(string newText, JsonObject expected)
    {
        JsonObject actual;
        JContainer spans;
        try { (actual, spans) = ParseBoth(newText); }
        catch (InvalidDataException) { throw new InvalidOperationException(Unsafe); }
        if (!JsonNode.DeepEquals(expected, actual)) throw new InvalidOperationException(Unsafe);
        _text = newText;
        _root = actual;
        _spans = spans;
        Reindex();
    }

    // ---- tree helpers ------------------------------------------------------------------------------------

    string[]? ArrayPathOf(string selectedKey)
    {
        if (!_paths.TryGetValue(selectedKey, out var path)) return null;
        if (GetAt(_root, path) is JsonArray { Count: 0 }) return path;
        return GetAt(_root, path[..^1]) is JsonArray ? path[..^1] : null;
    }

    JsonArray? ArrayOf(string selectedKey) => ArrayPathOf(selectedKey) is { } p ? GetAt(_root, p) as JsonArray : null;

    void Reindex()
    {
        _paths = new();
        if (_root.Count > 0) Walk(_root, new List<string>());
    }

    void Walk(JsonNode? node, List<string> path)
    {
        switch (node)
        {
            case JsonObject o when o.Count > 0: // empty {} / [] fall through and show as leaves so they can be filled
                foreach (var (k, v) in o) { path.Add(k); Walk(v, path); path.RemoveAt(path.Count - 1); }
                break;
            case JsonArray a when a.Count > 0:
                for (var i = 0; i < a.Count; i++) { path.Add(i.ToString()); Walk(a[i], path); path.RemoveAt(path.Count - 1); }
                break;
            default:
                _paths[string.Join(":", path)] = path.ToArray();
                break;
        }
    }

    static JsonNode? GetAt(JsonNode root, string[] path)
    {
        JsonNode? cur = root;
        foreach (var seg in path)
            cur = cur switch { JsonObject o => o[seg], JsonArray a => a[int.Parse(seg)], _ => null };
        return cur;
    }

    static string Display(JsonNode? n) => n switch
    {
        null => "",
        JsonValue v when v.GetValueKind() == JsonValueKind.String => v.GetValue<string>(),
        _ => n.ToJsonString(),
    };

    // Keep the original JSON type when the new text still fits it (number stays number, bool stays bool).
    static JsonNode Typed(string value, JsonNode? old)
    {
        if (old is JsonValue v && v.GetValueKind() is var kind && kind is JsonValueKind.Number or JsonValueKind.True or JsonValueKind.False)
        {
            try
            {
                if (JsonNode.Parse(value) is JsonValue parsed)
                {
                    var pk = parsed.GetValueKind();
                    if (kind == JsonValueKind.Number ? pk == JsonValueKind.Number : pk is JsonValueKind.True or JsonValueKind.False)
                        return parsed;
                }
            }
            catch (JsonException) { }
        }
        return JsonValue.Create(value);
    }
}
