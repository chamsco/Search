namespace Search.Core;

/// <summary>
/// A key as an agent writes it for `press` (Enter, Tab, Control+a, Shift+ArrowDown), in the fields
/// DevTools' Input.dispatchKeyEvent wants: key, code, the Windows key code, the text it types, and modifiers.
/// </summary>
public sealed record KeyChord(string Key, string Code, int KeyCode, string? Text, int Modifiers)
{
    public const int Alt = 1, Control = 2, Meta = 4, Shift = 8;

    static readonly Dictionary<string, (string Key, string Code, int Vk, string? Text)> Named = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Enter"] = ("Enter", "Enter", 13, "\r"), ["Return"] = ("Enter", "Enter", 13, "\r"),
        ["Tab"] = ("Tab", "Tab", 9, null), ["Escape"] = ("Escape", "Escape", 27, null), ["Esc"] = ("Escape", "Escape", 27, null),
        ["Backspace"] = ("Backspace", "Backspace", 8, null), ["Delete"] = ("Delete", "Delete", 46, null), ["Del"] = ("Delete", "Delete", 46, null),
        ["Space"] = (" ", "Space", 32, " "), [" "] = (" ", "Space", 32, " "),
        ["ArrowUp"] = ("ArrowUp", "ArrowUp", 38, null), ["ArrowDown"] = ("ArrowDown", "ArrowDown", 40, null),
        ["ArrowLeft"] = ("ArrowLeft", "ArrowLeft", 37, null), ["ArrowRight"] = ("ArrowRight", "ArrowRight", 39, null),
        ["Up"] = ("ArrowUp", "ArrowUp", 38, null), ["Down"] = ("ArrowDown", "ArrowDown", 40, null),
        ["Left"] = ("ArrowLeft", "ArrowLeft", 37, null), ["Right"] = ("ArrowRight", "ArrowRight", 39, null),
        ["Home"] = ("Home", "Home", 36, null), ["End"] = ("End", "End", 35, null),
        ["PageUp"] = ("PageUp", "PageUp", 33, null), ["PageDown"] = ("PageDown", "PageDown", 34, null),
        ["Insert"] = ("Insert", "Insert", 45, null),
    };

    static readonly Dictionary<string, int> Mods = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Alt"] = Alt, ["Control"] = Control, ["Ctrl"] = Control, ["ControlOrMeta"] = Control,
        ["Meta"] = Meta, ["Cmd"] = Meta, ["Command"] = Meta, ["Win"] = Meta, ["Shift"] = Shift,
    };

    /// <summary>Null when the text isn't a key this knows (the error then lists the names it takes).</summary>
    public static KeyChord? Parse(string chord)
    {
        if (string.IsNullOrEmpty(chord)) return null;
        // "+" alone, or a chord ending in "++", is the plus key.
        var parts = chord == "+" ? ["+"] : chord.EndsWith("++") ? [.. chord[..^2].Split('+'), "+"] : chord.Split('+');
        var mods = 0;
        for (var i = 0; i < parts.Length - 1; i++)
        {
            if (!Mods.TryGetValue(parts[i].Trim(), out var m)) return null;
            mods |= m;
        }
        var last = parts[^1];
        if (Named.TryGetValue(last.Trim().Length == 0 ? last : last.Trim(), out var named))
            return new KeyChord(named.Key, named.Code, named.Vk, (mods & (Control | Alt | Meta)) != 0 ? null : named.Text, mods);
        if (last.Length >= 2 && (last[0] is 'F' or 'f') && int.TryParse(last[1..], out var f) && f is >= 1 and <= 24)
            return new KeyChord("F" + f, "F" + f, 111 + f, null, mods);
        if (last.Length != 1) return null;
        var c = last[0];
        var shifted = (mods & Shift) != 0;
        string key = shifted && char.IsLetter(c) ? char.ToUpperInvariant(c).ToString() : c.ToString();
        string code; int vk;
        if (char.IsAsciiLetter(c)) { code = "Key" + char.ToUpperInvariant(c); vk = char.ToUpperInvariant(c); }
        else if (char.IsAsciiDigit(c)) { code = "Digit" + c; vk = c; }
        else
        {
            (code, vk) = c switch
            {
                '-' => ("Minus", 189), '=' => ("Equal", 187), '+' => ("Equal", 187), ',' => ("Comma", 188), '.' => ("Period", 190),
                '/' => ("Slash", 191), ';' => ("Semicolon", 186), '\'' => ("Quote", 222), '[' => ("BracketLeft", 219),
                ']' => ("BracketRight", 221), '\\' => ("Backslash", 220), '`' => ("Backquote", 192),
                _ => ("", 0),
            };
        }
        // A chord with Control, Alt or Meta is a shortcut: it types nothing.
        var text = (mods & (Control | Alt | Meta)) != 0 ? null : key;
        return new KeyChord(key, code, vk, text, mods);
    }

    public const string Known = "Enter, Tab, Escape, Backspace, Delete, Space, ArrowUp/Down/Left/Right, Home, End, PageUp, PageDown, Insert, F1–F24, a single character; with Control+, Alt+, Shift+, Meta+";
}
