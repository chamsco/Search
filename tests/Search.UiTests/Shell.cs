namespace Search.UiTests;

/// <summary>A command line as the test writes it, split like a shell would (quotes kept together).</summary>
static class Shell
{
    public static List<string> Split(string line)
    {
        var words = new List<string>();
        var cur = new System.Text.StringBuilder();
        var inWord = false; char? quote = null;
        foreach (var c in line)
        {
            if (quote is not null) { if (c == quote) quote = null; else cur.Append(c); continue; }
            if (c is '"' or '\'') { quote = c; inWord = true; continue; }
            if (char.IsWhiteSpace(c)) { if (inWord) { words.Add(cur.ToString()); cur.Clear(); inWord = false; } continue; }
            cur.Append(c); inWord = true;
        }
        if (inWord) words.Add(cur.ToString());
        return words;
    }
}
