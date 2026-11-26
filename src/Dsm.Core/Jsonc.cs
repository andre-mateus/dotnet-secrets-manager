using System.Text.Json.Nodes;

namespace Dsm.Core;

// Comment-aware span scanner + text patcher for secrets.json. Edits change only the text they must,
// so comments, indentation, line endings and everything else in the file stay exactly as written.

internal abstract class JNode { public int Start; public int End; }

internal sealed class JScalar : JNode { }

/// <summary>An object member (Name set, Start at the key) or an array item (Name null, Start at the value).</summary>
internal sealed class JEntry
{
    public string? Name;
    public int Start;
    public JNode Value = null!;
    public int Comma = -1; // position of the comma after this entry, or -1
    public int End => Value.End;
}

/// <summary>An object or array. Start is the opening bracket, End is just past the closing one.</summary>
internal sealed class JContainer : JNode
{
    public bool IsObject;
    public List<JEntry> Entries = [];
}

internal sealed class JsoncParser
{
    readonly string _s;
    int _i;

    JsoncParser(string s) => _s = s;

    /// <exception cref="FormatException"/>
    public static JContainer ParseRoot(string s)
    {
        var p = new JsoncParser(s);
        p.Trivia();
        return p.Value() as JContainer ?? throw new FormatException("Root must be an object");
    }

    void Trivia()
    {
        while (_i < _s.Length)
        {
            var c = _s[_i];
            if (char.IsWhiteSpace(c)) _i++;
            else if (c == '/' && Peek(1) == '/') { while (_i < _s.Length && _s[_i] != '\n') _i++; }
            else if (c == '/' && Peek(1) == '*')
            {
                var end = _s.IndexOf("*/", _i + 2, StringComparison.Ordinal);
                if (end < 0) throw new FormatException("Unterminated comment");
                _i = end + 2;
            }
            else break;
        }
    }

    char Peek(int n) => _i + n < _s.Length ? _s[_i + n] : '\0';

    JNode Value()
    {
        if (_i >= _s.Length) throw new FormatException("Unexpected end");
        return _s[_i] switch { '{' => Container(true), '[' => Container(false), '"' => Str(), _ => Literal() };
    }

    JScalar Str()
    {
        var start = _i++;
        while (_i < _s.Length && _s[_i] != '"') _i += _s[_i] == '\\' ? 2 : 1;
        if (_i >= _s.Length) throw new FormatException("Unterminated string");
        _i++;
        return new JScalar { Start = start, End = _i };
    }

    JScalar Literal()
    {
        var start = _i;
        while (_i < _s.Length && ",]}".IndexOf(_s[_i]) < 0 && !char.IsWhiteSpace(_s[_i]) && !(_s[_i] == '/' && Peek(1) is '/' or '*')) _i++;
        if (_i == start) throw new FormatException("Unexpected character");
        return new JScalar { Start = start, End = _i };
    }

    JContainer Container(bool isObject)
    {
        var c = new JContainer { IsObject = isObject, Start = _i };
        var close = isObject ? '}' : ']';
        _i++;
        while (true)
        {
            Trivia();
            if (_i >= _s.Length) throw new FormatException("Unterminated container");
            if (_s[_i] == close) { _i++; break; }
            var e = new JEntry { Start = _i };
            if (isObject)
            {
                if (_s[_i] != '"') throw new FormatException("Expected a property name");
                var key = Str();
                e.Name = JsonNode.Parse(_s.Substring(key.Start, key.End - key.Start))!.GetValue<string>();
                Trivia();
                if (Peek(0) != ':') throw new FormatException("Expected ':'");
                _i++;
                Trivia();
            }
            e.Value = Value();
            c.Entries.Add(e);
            Trivia();
            if (Peek(0) == ',') { e.Comma = _i; _i++; }
            else if (_i < _s.Length && _s[_i] != close) throw new FormatException("Expected ',' or closing bracket");
        }
        c.End = _i;
        return c;
    }
}

internal static class JsoncEdit
{
    /// <summary>Find the node at a path of property names / array indexes; fills the chain of (container, entry index) when asked.</summary>
    public static JNode? Find(JContainer root, string[] path, List<(JContainer Container, int Index)>? chain = null)
    {
        JNode cur = root;
        foreach (var seg in path)
        {
            if (cur is not JContainer c) return null;
            var idx = c.IsObject
                ? c.Entries.FindIndex(e => e.Name == seg)
                : int.TryParse(seg, out var n) && n >= 0 && n < c.Entries.Count ? n : -1;
            if (idx < 0) return null;
            chain?.Add((c, idx));
            cur = c.Entries[idx].Value;
        }
        return cur;
    }

    public static string Replace(string text, JNode node, string newText) =>
        text[..node.Start] + newText + text[node.End..];

    /// <summary>
    /// Remove the entry at <paramref name="path"/> (and its comma). Comments are never deleted. If that leaves its object section holding
    /// nothing but whitespace, the whole section is removed instead (repeatedly); <paramref name="removedPath"/> says which path went.
    /// </summary>
    public static string Remove(string text, JContainer root, string[] path, out string[] removedPath)
    {
        var chain = new List<(JContainer Container, int Index)>();
        if (Find(root, path, chain) is null) throw new InvalidOperationException("Path not found");
        var k = chain.Count - 1;
        while (k > 0 && chain[k].Container.IsObject && chain[k].Container.Entries.Count == 1 && IsBlankExcept(text, chain[k].Container, 0))
            k--;
        removedPath = path[..(k + 1)];
        return RemoveEntry(text, chain[k].Container, chain[k].Index);
    }

    static bool IsBlankExcept(string text, JContainer c, int idx)
    {
        var e = c.Entries[idx];
        bool Blank(int from, int to, int comma) => text[from..to].Where((ch, i) => from + i != comma).All(char.IsWhiteSpace);
        return Blank(c.Start + 1, e.Start, -1) && Blank(e.End, c.End - 1, e.Comma);
    }

    static string RemoveEntry(string text, JContainer c, int idx)
    {
        var e = c.Entries[idx];
        var cuts = new List<(int Start, int Len)> { (e.Start, e.End - e.Start) };
        if (e.Comma >= 0) cuts.Add((e.Comma, 1));
        else if (idx > 0 && c.Entries[idx - 1].Comma >= 0) cuts.Add((c.Entries[idx - 1].Comma, 1)); // last entry: drop the comma before it
        foreach (var (start, len) in cuts.OrderByDescending(x => x.Start)) text = text.Remove(start, len);

        // If the entry sat alone on its line(s), drop the now-blank line. A comment that was on the line keeps it alive.
        var from = e.Start - cuts.Count(x => x.Start < e.Start); // a comma cut before the entry shifts it left
        var lineStart = from == 0 ? 0 : text.LastIndexOf('\n', from - 1) + 1;
        var lineEnd = text.IndexOf('\n', from);
        if (lineEnd < 0) lineEnd = text.Length;
        if (lineStart <= lineEnd && string.IsNullOrWhiteSpace(text[lineStart..lineEnd]))
            text = text.Remove(lineStart, Math.Min(lineEnd + 1, text.Length) - lineStart);
        return text;
    }

    /// <summary>Insert <paramref name="entry"/> (`"name": value` or just a value) as the last entry of the container.</summary>
    public static string Insert(string text, JContainer c, string entry)
    {
        var nl = text.Contains("\r\n") ? "\r\n" : "\n";
        var unit = text.Contains("\n\t") ? "\t" : "  ";
        entry = entry.Replace("\r\n", "\n");
        string Reindent(string ind) => entry.Replace("\n", nl + ind);
        var parentIndent = LineIndent(text, c.Start);

        if (c.Entries.Count == 0)
        {
            var close = c.End - 1;
            var inner = text[(c.Start + 1)..close];
            var ind = parentIndent + unit;
            if (inner.Trim().Length == 0 && !inner.Contains('\n'))
            {
                if (!c.IsObject && !entry.Contains('\n')) return text[..(c.Start + 1)] + entry + text[close..];
                return text[..(c.Start + 1)] + nl + ind + Reindent(ind) + nl + parentIndent + text[close..];
            }
            var lineStart = text.LastIndexOf('\n', close - 1) + 1;
            if (text[lineStart..close].Trim().Length == 0) // closing bracket alone on its line
                return text[..lineStart] + ind + Reindent(ind) + nl + text[lineStart..];
            return text[..close] + nl + ind + Reindent(ind) + nl + parentIndent + text[close..];
        }

        var last = c.Entries[^1];
        var trailing = last.Comma >= 0; // file uses trailing commas: keep that style
        var p = trailing ? last.Comma + 1 : last.End;
        var eol = text.IndexOf('\n', p);
        var closeIsLater = eol >= 0 && c.End - 1 >= eol;
        if (closeIsLater && OnlyTrivia(text[p..eol]))
        {
            // New line after the last entry's line, so a trailing comment on that line stays with its own entry.
            var entryIndent = EntryIndent(text, last) ?? parentIndent + unit;
            var at = eol > 0 && text[eol - 1] == '\r' ? eol - 1 : eol;
            var line = nl + entryIndent + Reindent(entryIndent) + (trailing ? "," : "");
            text = text[..at] + line + text[at..];
            return trailing ? text : text[..last.End] + "," + text[last.End..];
        }
        return trailing
            ? text[..(last.Comma + 1)] + " " + entry + text[(last.Comma + 1)..]
            : text[..last.End] + ", " + entry + text[last.End..];
    }

    static string LineIndent(string text, int pos)
    {
        var start = pos == 0 ? 0 : text.LastIndexOf('\n', pos - 1) + 1;
        var end = start;
        while (end < pos && (text[end] == ' ' || text[end] == '\t')) end++;
        return text[start..end];
    }

    // The entry's own line indent, only if the entry starts that line.
    static string? EntryIndent(string text, JEntry e)
    {
        var indent = LineIndent(text, e.Start);
        var lineStart = e.Start == 0 ? 0 : text.LastIndexOf('\n', e.Start - 1) + 1;
        return lineStart + indent.Length == e.Start ? indent : null;
    }

    static bool OnlyTrivia(string s)
    {
        var i = 0;
        while (i < s.Length)
        {
            if (char.IsWhiteSpace(s[i])) i++;
            else if (s[i] == '/' && i + 1 < s.Length && s[i + 1] == '/') return true;
            else if (s[i] == '/' && i + 1 < s.Length && s[i + 1] == '*')
            {
                var end = s.IndexOf("*/", i + 2, StringComparison.Ordinal);
                if (end < 0) return false;
                i = end + 2;
            }
            else return false;
        }
        return true;
    }
}
