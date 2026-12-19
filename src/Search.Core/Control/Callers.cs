namespace Search.Core;

/// <summary>
/// Who is running search-cli, for the "… is controlling Search" pill: the first known agent among its
/// parent processes, else the app that owns the chain. Display only; it never changes what a command may do.
/// </summary>
public static class Callers
{
    static readonly (string Exe, string Name)[] Agents =
    [
        ("claude", "Claude Code"), ("codex", "Codex"), ("cursor-agent", "Cursor Agent"), ("gemini", "Gemini CLI"),
        ("opencode", "OpenCode"), ("aider", "Aider"), ("amp", "Amp"), ("goose", "Goose"), ("crush", "Crush"),
        ("droid", "Droid"), ("qwen", "Qwen Code"), ("copilot", "Copilot CLI"), ("kiro", "Kiro"), ("cline", "Cline"),
    ];

    static readonly (string Exe, string Name)[] Apps =
    [
        ("code", "VS Code"), ("cursor", "Cursor"), ("windsurf", "Windsurf"), ("zed", "Zed"), ("windowsterminal", "Terminal"),
        ("wezterm-gui", "WezTerm"), ("alacritty", "Alacritty"), ("idea64", "IntelliJ IDEA"), ("rider64", "Rider"),
    ];

    /// <summary>Process names (without .exe), nearest first.</summary>
    public static string? Name(IEnumerable<string> chain)
    {
        var names = chain.Select(Clean).ToList();
        foreach (var n in names)
            foreach (var (exe, name) in Agents)
                if (n == exe) return name;
        foreach (var n in names)
            foreach (var (exe, name) in Apps)
                if (n == exe) return name;
        return null;
    }

    static string Clean(string exe)
    {
        var n = Path.GetFileName(exe).ToLowerInvariant();
        return n.EndsWith(".exe") ? n[..^4] : n;
    }

    /// <summary>What the page pill says; at most 40 characters of a name, no control characters.</summary>
    public static string Pill(string? caller)
    {
        var who = new string((caller ?? "").Where(c => !char.IsControl(c)).Take(40).ToArray()).Trim();
        return who.Length == 0 ? $"The {ControlWire.Command} command is controlling Search" : $"{who} is controlling Search";
    }
}
