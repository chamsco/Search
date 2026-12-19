using System.Text;
using System.Text.Json;

namespace Search.Core;

/// <summary>
/// A batch line split into words the way a POSIX shell would (single quotes keep everything, double quotes
/// take \" and \\, a backslash outside quotes escapes the next character), or a JSON array of strings.
/// </summary>
public static class Words
{
    public static List<string> Split(string line)
    {
        var t = line.Trim();
        if (t.StartsWith('['))
        {
            try
            {
                var arr = JsonSerializer.Deserialize<List<string>>(t);
                if (arr is not null) return arr;
            }
            catch (JsonException) { /* not JSON: read it as words */ }
        }
        var words = new List<string>();
        var cur = new StringBuilder();
        var inWord = false;
        for (var i = 0; i < t.Length; i++)
        {
            var c = t[i];
            if (char.IsWhiteSpace(c)) { if (inWord) { words.Add(cur.ToString()); cur.Clear(); inWord = false; } continue; }
            inWord = true;
            if (c == '\'')
            {
                var end = t.IndexOf('\'', i + 1);
                if (end < 0) throw new ControlException("usage_error", "a ' quote is never closed: " + line);
                cur.Append(t, i + 1, end - i - 1);
                i = end;
            }
            else if (c == '"')
            {
                i++;
                for (; i < t.Length && t[i] != '"'; i++)
                {
                    if (t[i] == '\\' && i + 1 < t.Length && t[i + 1] is '"' or '\\' or '$' or '`') i++;
                    cur.Append(t[i]);
                }
                if (i >= t.Length) throw new ControlException("usage_error", "a \" quote is never closed: " + line);
            }
            else if (c == '\\' && i + 1 < t.Length) cur.Append(t[++i]);
            else cur.Append(c);
        }
        if (inWord) words.Add(cur.ToString());
        return words;
    }

    /// <summary>Batch input: one command a line; blank lines and lines starting with # are skipped.</summary>
    public static List<List<string>> Lines(string text) =>
        text.Split('\n').Select(l => l.TrimEnd('\r')).Where(l => l.Trim().Length > 0 && !l.TrimStart().StartsWith('#')).Select(Split).ToList();
}
