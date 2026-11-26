using System.Text;

namespace Dsm.Core;

public static class EnvFormat
{
    public static string Export(IDictionary<string, string> secrets)
    {
        var sb = new StringBuilder();
        foreach (var (k, v) in secrets)
            sb.Append(k.Replace(":", "__")).Append("=\"")
              .Append(v.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", "\\r").Replace("\n", "\\n"))
              .Append("\"\n");
        return sb.ToString();
    }

    public static SortedDictionary<string, string> Import(string text)
    {
        var result = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var raw in text.Split('\n'))
        {
            var line = raw.Trim();
            if (line.Length == 0 || line[0] == '#') continue;
            var eq = line.IndexOf('=');
            if (eq <= 0) continue;
            var key = line[..eq].Trim().Replace("__", ":");
            var val = line[(eq + 1)..].Trim();
            if (val.Length >= 2 && val[0] == '"' && val[^1] == '"') val = Unescape(val[1..^1]);
            result[key] = val;
        }
        return result;
    }

    static string Unescape(string s)
    {
        var sb = new StringBuilder();
        for (var i = 0; i < s.Length; i++)
        {
            if (s[i] == '\\' && i + 1 < s.Length)
            {
                i++;
                sb.Append(s[i] switch { 'n' => '\n', 'r' => '\r', var c => c });
            }
            else sb.Append(s[i]);
        }
        return sb.ToString();
    }
}
