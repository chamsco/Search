using System.Text;

namespace Search.Core;

/// <summary>One line of a page snapshot, as the page script reads it (an element with a role, a name, its state).</summary>
public sealed class SnapNode
{
    /// <summary>The element's ref number (@eN), for anything an agent can act on; null for plain text and headings without one.</summary>
    public int? Ref { get; set; }
    public string Role { get; set; } = "";
    public string Name { get; set; } = "";
    public string? Value { get; set; }
    public List<string> States { get; set; } = [];
    public int Depth { get; set; }
    /// <summary>Text of a paragraph, list item or cell in a full snapshot.</summary>
    public string? Text { get; set; }
}

/// <summary>
/// How a snapshot reads in the terminal, and what an action changed: the shape agent-browser and Ardia use
/// (`- button "Save" [ref=e4]`), so an agent that knows either reads this one without learning anything.
/// </summary>
public static class AgentSnapshot
{
    public const int NameCap = 100;

    public static string Line(SnapNode n, bool indent = true)
    {
        var sb = new StringBuilder();
        if (indent) sb.Append(' ', Math.Max(0, n.Depth) * 2);
        sb.Append("- ").Append(n.Role);
        if (n.Name.Length > 0) sb.Append(" \"").Append(Clip(n.Name).Replace("\"", "\\\"")).Append('"');
        var bits = new List<string>(n.States);
        if (n.Ref is int r) bits.Add("ref=e" + r);
        if (bits.Count > 0) sb.Append(" [").Append(string.Join(", ", bits)).Append(']');
        if (n.Value is { Length: > 0 } v) sb.Append(": ").Append(Clip(v.ReplaceLineEndings(" ")));
        else if (n.Text is { Length: > 0 } t) sb.Append(": ").Append(t);
        return sb.ToString();
    }

    /// <summary>A line without its indent and leading "- ", for change reports.</summary>
    static string Body(SnapNode n) => Line(n, indent: false)[2..];

    public static string Clip(string s) => s.Length <= NameCap ? s : s[..NameCap] + "…";

    /// <summary>The whole snapshot, cut at about maxChars with a line that says how to see the rest.</summary>
    public static string Render(IReadOnlyList<SnapNode> nodes, int maxChars, out bool cut)
    {
        var sb = new StringBuilder();
        cut = false;
        for (var i = 0; i < nodes.Count; i++)
        {
            var line = Line(nodes[i]);
            if (maxChars > 0 && sb.Length + line.Length > maxChars)
            {
                sb.Append($"… {nodes.Count - i} more lines: snapshot -s <css> for one part, or --max-output 0 for all");
                cut = true;
                break;
            }
            sb.Append(line).Append('\n');
        }
        return sb.ToString().TrimEnd('\n');
    }

    /// <summary>
    /// What an action changed on the same page, compared by ref: + new, ~ changed (with what it was), - gone.
    /// A ref names one element for as long as its document lives, so every ref not listed still means what it meant.
    /// </summary>
    public static List<string> Changes(IReadOnlyList<SnapNode> before, IReadOnlyList<SnapNode> after, int cap = 40)
    {
        var old = before.Where(n => n.Ref is not null).GroupBy(n => n.Ref!.Value).ToDictionary(g => g.Key, g => g.First());
        var now = after.Where(n => n.Ref is not null).Select(n => n.Ref!.Value).ToHashSet();
        var lines = new List<string>();
        foreach (var n in after)
        {
            if (n.Ref is not int r) continue;
            if (!old.TryGetValue(r, out var was)) lines.Add("+ " + Body(n));
            else
            {
                var a = Body(was); var b = Body(n);
                if (a != b) lines.Add($"~ {b} (was: {Body(new SnapNode { Role = was.Role, Name = was.Name, Value = was.Value, States = was.States })})");
            }
        }
        var gone = old.Keys.Where(r => !now.Contains(r)).OrderBy(r => r).ToList();
        if (gone.Count is > 0 and <= 5) foreach (var r in gone) lines.Add("- " + Body(old[r]));
        else if (gone.Count > 5) lines.Add($"- {gone.Count} removed: " + string.Join(' ', gone.Select(r => "e" + r)));
        if (lines.Count > cap)
        {
            var more = lines.Count - cap;
            lines = lines.Take(cap).ToList();
            lines.Add($"… {more} more changes: snapshot -i lists the page as it is now");
        }
        return lines;
    }

    /// <summary>
    /// Page text, titles and names reach the terminal with their control characters shown as \u00NN,
    /// so a page can't write escape sequences (a clipboard write, a screen clear) through the CLI.
    /// </summary>
    public static string Inert(string s, bool keepBreaks = true)
    {
        StringBuilder? sb = null;
        for (var i = 0; i < s.Length; i++)
        {
            var c = s[i];
            var control = (c < 0x20 && !(keepBreaks && (c == '\n' || c == '\t' || c == '\r'))) || (c >= 0x7F && c <= 0x9F);
            if (!control) { sb?.Append(c); continue; }
            sb ??= new StringBuilder(s, 0, i, s.Length + 16);
            sb.Append("\\u").Append(((int)c).ToString("x4"));
        }
        return sb?.ToString() ?? s;
    }

    /// <summary>A URL with the values of keys that look like credentials hidden, for change reports.</summary>
    public static string Redact(string url)
    {
        var q = url.IndexOf('?');
        if (q < 0) return url;
        var hash = url.IndexOf('#', q);
        var query = hash < 0 ? url[(q + 1)..] : url[(q + 1)..hash];
        string[] secret = ["code", "token", "pass", "secret", "key", "sig", "auth", "session", "state", "nonce"];
        var parts = query.Split('&').Select(p =>
        {
            var eq = p.IndexOf('=');
            if (eq < 0) return p;
            var k = p[..eq].ToLowerInvariant();
            return secret.Any(s => k.Contains(s)) ? p[..(eq + 1)] + "…" : p;
        });
        return url[..(q + 1)] + string.Join('&', parts) + (hash < 0 ? "" : url[hash..]);
    }
}
