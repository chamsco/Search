using System.Globalization;

namespace Search.Core;

/// <summary>
/// The window's colour theme: a named preset (its tint and character) and, over it, an accent colour of your own.
/// The tint is mixed into the window's grounds and its ink, so the column, the card, the field and the
/// new tab's orb all lean toward it; light and dark stay a separate choice (Auto, Light, Dark).
/// </summary>
public static class Themes
{
    /// <summary>A preset. Tint null: neutral greys. Mono: pure black and white, no grey lift.</summary>
    public sealed record Preset(string Name, string? Tint, bool Mono = false, bool Warm = false);

    public static readonly IReadOnlyList<Preset> Presets =
    [
        new("Ask", null),
        new("Ink", "#5B6B80"),
        new("Paper", "#C9B48C", Warm: true),
        new("Sage", "#7FA88C"),
        new("Dusk", "#7C6CD0"),
        new("Rose", "#D27A9C"),
        new("Ember", "#DB844A"),
        new("Mono", null, Mono: true),
    ];

    /// <summary>The accent swatches under the presets; the last place in the row is the picker for any colour.</summary>
    public static readonly IReadOnlyList<string> Swatches =
        ["#5B8DEF", "#9B87F5", "#E26BA5", "#E5534B", "#E8913C", "#D9B53C", "#5FB36B", "#9AA0A6"];

    public static Preset Find(string? name) =>
        Presets.FirstOrDefault(p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase)) ?? Presets[0];

    /// <summary>The tint in force: your own colour if you picked one, else the preset's. Null: none.</summary>
    public static (byte R, byte G, byte B)? Tint(string? preset, string? accent) =>
        Parse(accent) ?? Parse(Find(preset).Tint);

    /// <summary>"#RRGGBB" or "RRGGBB" (also "#RGB"), any case. Anything else: null.</summary>
    public static (byte R, byte G, byte B)? Parse(string? hex)
    {
        if (string.IsNullOrWhiteSpace(hex)) return null;
        var h = hex.Trim().TrimStart('#');
        if (h.Length == 3) h = string.Concat(h.Select(c => new string(c, 2)));
        if (h.Length != 6 || !int.TryParse(h, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var v)) return null;
        return ((byte)(v >> 16), (byte)(v >> 8 & 255), (byte)(v & 255));
    }

    public static string Hex((byte R, byte G, byte B) c) => $"#{c.R:X2}{c.G:X2}{c.B:X2}";

    /// <summary>A colour from hue (0–360), saturation and value (0–1): the picker's square.</summary>
    public static (byte R, byte G, byte B) FromHsv(double h, double s, double v)
    {
        h = ((h % 360) + 360) % 360;
        s = Math.Clamp(s, 0, 1); v = Math.Clamp(v, 0, 1);
        var c = v * s;
        var x = c * (1 - Math.Abs(h / 60 % 2 - 1));
        var m = v - c;
        var (r, g, b) = (int)(h / 60) switch
        {
            0 => (c, x, 0.0), 1 => (x, c, 0.0), 2 => (0.0, c, x),
            3 => (0.0, x, c), 4 => (x, 0.0, c), _ => (c, 0.0, x),
        };
        byte B(double t) => (byte)Math.Round((t + m) * 255);
        return (B(r), B(g), B(b));
    }

    /// <summary>A grey mixed toward the tint: by more in a dark window, where a little colour shows less.</summary>
    public static (byte R, byte G, byte B) Mix(double grey, (byte R, byte G, byte B)? tint, double amount)
    {
        var g = grey * 255;
        if (tint is not { } t) { var b = (byte)Math.Round(g); return (b, b, b); }
        byte M(byte c) => (byte)Math.Round(g * (1 - amount) + c * amount);
        return (M(t.R), M(t.G), M(t.B));
    }
}
