using System.Windows;
using System.Windows.Media;
using Microsoft.Win32;

namespace Search.App;

/// <summary>
/// Every colour is a pair, one for a light window and one for a dark.
/// Values are lifted from Sources/Search/Design.swift (Palette.NS and Greys.frame).
/// Brushes live in Application.Resources under these keys and are swapped
/// when the look changes, so every view that uses DynamicResource follows.
/// </summary>
public static class Palette
{
    public enum Look { System, Light, Dark }

    static Color White(double v) { var b = (byte)Math.Round(v * 255); return Color.FromRgb(b, b, b); }
    static Color Shade(bool dark, double light, double darkAlpha) =>
        dark ? Color.FromArgb((byte)Math.Round(darkAlpha * 255), 255, 255, 255)
             : Color.FromArgb((byte)Math.Round(light * 255), 0, 0, 0);

    public static bool IsDark { get; private set; }

    /// <summary>The theme panel's choice: a preset and an accent of your own (Themes). Set before Apply.</summary>
    public static string Preset { get; set; } = "Ask";
    public static string Accent { get; set; } = "";

    /// <summary>The tint in force, for what draws itself (the orb, the sweep). Null: neutral.</summary>
    public static Color? Tint { get; private set; }

    public static bool SystemIsDark()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return key?.GetValue("AppsUseLightTheme") is int v && v == 0;
        }
        catch { return false; }
    }

    public static void Apply(ResourceDictionary r, Look look)
    {
        var dark = look switch { Look.Dark => true, Look.Light => false, _ => SystemIsDark() };
        IsDark = dark;
        var preset = Search.Core.Themes.Find(Preset);
        var tint = Search.Core.Themes.Tint(Preset, Accent);
        Tint = tint is { } tc ? Color.FromRgb(tc.R, tc.G, tc.B) : null;
        // How far each grey leans toward the tint: grounds most, lines a little less, the ink only a touch.
        double Lean(double light, double darkAmount) => (dark ? darkAmount : light) * (preset.Warm && !dark ? 1.6 : 1);
        Color T(double l, double d, double lean)
        {
            var g = dark ? d : l;
            if (preset.Mono) g = dark ? Math.Max(0, (g - 0.11) * 1.1) : Math.Min(1, g + (1 - g) * 0.35);
            var (r0, g0, b0) = Search.Core.Themes.Mix(g, tint, lean);
            return Color.FromRgb(r0, g0, b0);
        }
        void Set(string key, Color c) { var b = new SolidColorBrush(c); b.Freeze(); r[key] = b; r[key + ".Color"] = c; }

        Set("Ground", T(1.0, 0.11, Lean(0.05, 0.13)));
        Set("Ink", preset.Mono ? White(dark ? 1.0 : 0.0) : T(0.09, 0.93, Lean(0.10, 0.06)));
        Set("Muted", T(0.55, 0.58, Lean(0.12, 0.10)));
        Set("Faint", T(0.83, 0.32, Lean(0.10, 0.12)));
        Set("Hairline", T(0.91, 0.20, Lean(0.08, 0.12)));
        Set("Wash", T(0.937, 0.175, Lean(0.08, 0.14)));
        Set("Hover", T(0.965, 0.15, Lean(0.07, 0.14)));
        Set("Frame", T(0.955, 0.075, Lean(0.09, 0.16)));
        Set("Card.Deep", T(0.925, 0.085, Lean(0.09, 0.15)));
        Set("Safe", dark ? Color.FromRgb(74, 222, 128) : Color.FromRgb(20, 128, 61));
        Set("Unsafe", dark ? Color.FromRgb(250, 191, 36) : Color.FromRgb(181, 84, 10));

        // Greys.frame: the column's rows, pins and buttons on the window's ground beside the card.
        Set("Row.Wash", Shade(dark, 0.0628, 0.0865));
        Set("Row.Hover", Shade(dark, 0.0419, 0.0595));
        Set("Row.Tile", Shade(dark, 0.0314, 0.0432));
        Set("Row.PinLive", Shade(dark, 0.0995, 0.1243));
        Set("Row.Muted", Shade(dark, 0.4241, 0.5459));
        Set("Row.Faint", Shade(dark, 0.1309, 0.2649));
        Set("Mark.Fill", dark ? Color.FromArgb(15, 237, 237, 237) : Color.FromArgb(15, 23, 23, 23));
        Set("Close.Hover", Color.FromRgb(196, 43, 28));
    }
}
