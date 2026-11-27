namespace Dsm.Core;

/// <summary>What a character of JSON-with-comments is, for colouring.</summary>
public enum JsonToken : byte { Plain, Key, String, Number, Keyword, Comment, Punctuation }

/// <summary>
/// Sorts every character of JSON-with-comments into a <see cref="JsonToken"/>. It colours; it does not validate, so it copes
/// with half-typed and broken text (an unterminated string just runs to the end of its line).
/// </summary>
public static class JsonLexer
{
    /// <summary>
    /// Classify one line. <paramref name="inBlockComment"/> carries "inside /* ... */" from one line to the next: pass the same
    /// variable for every line of a text, starting with false.
    /// </summary>
    /// <returns>One token per character of <paramref name="line"/>.</returns>
    public static JsonToken[] ClassifyLine(string line, ref bool inBlockComment)
    {
        var kinds = new JsonToken[line.Length];
        var i = 0;
        while (i < line.Length)
        {
            if (inBlockComment)
            {
                var close = line.IndexOf("*/", i, StringComparison.Ordinal);
                var stop = close < 0 ? line.Length : close + 2;
                Fill(kinds, i, stop, JsonToken.Comment);
                if (close >= 0) inBlockComment = false;
                i = stop;
                continue;
            }

            var c = line[i];
            var next = i + 1 < line.Length ? line[i + 1] : '\0';
            if (c == '/' && next == '/') { Fill(kinds, i, line.Length, JsonToken.Comment); break; }
            if (c == '/' && next == '*') { inBlockComment = true; Fill(kinds, i, i + 2, JsonToken.Comment); i += 2; continue; }

            if (c == '"')
            {
                var end = StringEnd(line, i);
                Fill(kinds, i, end, FollowedByColon(line, end) ? JsonToken.Key : JsonToken.String);
                i = end;
            }
            else if (c is '{' or '}' or '[' or ']' or ',' or ':') { kinds[i++] = JsonToken.Punctuation; }
            else if (char.IsAsciiDigit(c) || (c == '-' && char.IsAsciiDigit(next)))
            {
                var end = i + 1;
                while (end < line.Length && (char.IsAsciiDigit(line[end]) || line[end] is '.' or 'e' or 'E' or '+' or '-')) end++;
                Fill(kinds, i, end, JsonToken.Number);
                i = end;
            }
            else if (char.IsAsciiLetter(c))
            {
                var end = i + 1;
                while (end < line.Length && (char.IsAsciiLetterOrDigit(line[end]) || line[end] == '_')) end++;
                if (line.AsSpan(i, end - i) is "true" or "false" or "null") Fill(kinds, i, end, JsonToken.Keyword);
                i = end;
            }
            else i++;
        }
        return kinds;
    }

    /// <summary>Classify a whole text, one array per line (lines are split on '\n'; a trailing '\r' is just another character).</summary>
    public static JsonToken[][] Classify(string text)
    {
        var inBlock = false;
        return text.Split('\n').Select(line => ClassifyLine(line, ref inBlock)).ToArray();
    }

    // Index just past the closing quote of the string that starts at `start` (or the end of the line when it is not closed).
    static int StringEnd(string line, int start)
    {
        for (var j = start + 1; j < line.Length; j++)
        {
            if (line[j] == '\\') j++;
            else if (line[j] == '"') return j + 1;
        }
        return line.Length;
    }

    // A string is a property name when a colon follows it (after any spaces) on the same line.
    static bool FollowedByColon(string line, int index)
    {
        while (index < line.Length && line[index] is ' ' or '\t') index++;
        return index < line.Length && line[index] == ':';
    }

    static void Fill(JsonToken[] kinds, int from, int to, JsonToken kind)
    {
        for (var i = from; i < to; i++) kinds[i] = kind;
    }
}
