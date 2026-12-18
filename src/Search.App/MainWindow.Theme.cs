using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Search.Core;

namespace Search.App;

/// <summary>
/// The theme panel, opened from the empty tab's corner: Auto / Light / Dark, eight presets, accent swatches and a
/// picker for any colour (with its hex). Picking one wipes the old look away behind a ribbon of dust in the new colour.
/// </summary>
public partial class MainWindow
{
    Popup? themePopup;
    StackPanel? themeBody;
    Border? pickerBox;
    bool pickerOpen;

    void ThemeDoor_Click(object sender, RoutedEventArgs e)
    {
        themePopup ??= MakeThemePopup();
        if (themePopup.IsOpen) { themePopup.IsOpen = false; return; }
        pickerOpen = Shared.Prefs.Data.Accent.Length > 0 && !Themes.Swatches.Contains(Shared.Prefs.Data.Accent, StringComparer.OrdinalIgnoreCase);
        FillThemePanel();
        themePopup.IsOpen = true;
        App.Trace("theme panel opened");
    }

    Popup MakeThemePopup()
    {
        themeBody = new StackPanel();
        var sheet = new Border { Style = (Style)FindResource("Sheet"), Padding = new Thickness(12), Width = 284, Margin = new Thickness(16, 16, 16, 24), Child = themeBody };
        // A popup inherits from the button it opens from, whose font is the icon font: give it the window's own text.
        sheet.SetResourceReference(TextElement.FontFamilyProperty, "Text");
        sheet.SetValue(TextElement.FontSizeProperty, 12.0);
        sheet.Effect = new DropShadowEffect { Color = Colors.Black, Opacity = 0.14, BlurRadius = 22, ShadowDepth = 6, Direction = 270 };
        AutomationProperties.SetAutomationId(sheet, "ThemePanel");
        var popup = new Popup
        {
            AllowsTransparency = true, StaysOpen = false, PlacementTarget = ThemeDoor, Placement = PlacementMode.Top,
            HorizontalOffset = -(284 + 32 - 30) + 16, VerticalOffset = 18, PopupAnimation = PopupAnimation.Fade, Child = sheet,
        };
        // It belongs to the empty tab: gone with it.
        Blank.IsVisibleChanged += (_, _) => { if (!Blank.IsVisible) popup.IsOpen = false; };
        return popup;
    }

    static Color C((byte R, byte G, byte B) c) => Color.FromRgb(c.R, c.G, c.B);

    /// <summary>Builds the panel's rows for the theme now in force (called again after every change).</summary>
    void FillThemePanel()
    {
        if (themeBody is null) return;
        themeBody.Children.Clear();
        var d = Shared.Prefs.Data;
        var dark = Palette.IsDark;

        // A little preview of the field on the window's ground, as the new tab shows it.
        var preview = new Border { Height = 58, CornerRadius = new CornerRadius(10), Margin = new Thickness(0, 0, 0, 10), Padding = new Thickness(18, 0, 18, 0) };
        preview.Background = new LinearGradientBrush((Color)FindResource("Frame.Color"), (Color)FindResource("Card.Deep.Color"), 0);
        var field = new Border { Height = 30, CornerRadius = new CornerRadius(15), VerticalAlignment = VerticalAlignment.Center, BorderThickness = new Thickness(1), Padding = new Thickness(12, 0, 10, 0) };
        field.SetResourceReference(Border.BackgroundProperty, "Ground");
        field.SetResourceReference(Border.BorderBrushProperty, "Hairline");
        var row = new DockPanel();
        var mic = new TextBlock { Text = "\uE720", FontFamily = (FontFamily)FindResource("Glyphs"), FontSize = 11, VerticalAlignment = VerticalAlignment.Center };
        mic.SetResourceReference(TextBlock.ForegroundProperty, "Muted");
        DockPanel.SetDock(mic, Dock.Right);
        row.Children.Add(mic);
        var hint = new TextBlock { Text = "Search or ask", FontSize = 12, VerticalAlignment = VerticalAlignment.Center };
        hint.SetResourceReference(TextBlock.ForegroundProperty, "Muted");
        row.Children.Add(hint);
        field.Child = row;
        preview.Child = field;
        themeBody.Children.Add(preview);

        // Auto / Light / Dark.
        var looks = new Border { CornerRadius = new CornerRadius(14), Padding = new Thickness(2), Margin = new Thickness(0, 0, 0, 12) };
        looks.SetResourceReference(Border.BackgroundProperty, "Row.Tile");
        var lookRow = new UniformGrid { Columns = 3 };
        foreach (var (label, glyph, choice) in new[] { ("Auto", "\uE793", LookChoice.System), ("Light", "\uE706", LookChoice.Light), ("Dark", "\uE708", LookChoice.Dark) })
        {
            var on = d.Look == choice;
            var b = new Button { Style = (Style)FindResource("ModeChip"), Height = 26, Content = new StackPanel { Orientation = Orientation.Horizontal, Children =
            {
                new TextBlock { Text = glyph, FontFamily = (FontFamily)FindResource("Glyphs"), FontSize = 11, Margin = new Thickness(0, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center },
                new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center },
            } } };
            AutomationProperties.SetName(b, "Look " + label);
            if (on) { b.SetResourceReference(BackgroundProperty, "Ground"); b.SetResourceReference(ForegroundProperty, "Ink"); }
            else b.Background = Brushes.Transparent;
            b.Click += (_, _) => ChangeTheme(p => p.Look = choice);
            lookRow.Children.Add(b);
        }
        looks.Child = lookRow;
        themeBody.Children.Add(looks);

        // The presets: each card in its own ground and ink, with a stroke of its tint.
        var presets = new UniformGrid { Columns = 4, Margin = new Thickness(-3, 0, -3, 6) };
        foreach (var p in Themes.Presets)
        {
            var tint = Themes.Parse(p.Tint);
            var ground = p.Mono ? (dark ? Colors.Black : Colors.White) : C(Themes.Mix(dark ? 0.11 : 1.0, tint, dark ? 0.16 : (p.Warm ? 0.14 : 0.07)));
            var ink = p.Mono ? (dark ? Colors.White : Colors.Black) : C(Themes.Mix(dark ? 0.93 : 0.09, tint, dark ? 0.10 : 0.12));
            var stroke = tint is { } t ? C(t) : (dark ? Color.FromRgb(150, 150, 150) : Color.FromRgb(120, 120, 120));
            var selected = string.Equals(d.ThemePreset, p.Name, StringComparison.OrdinalIgnoreCase) && d.Accent.Length == 0;
            var card = new Border
            {
                Height = 44, CornerRadius = new CornerRadius(8), Background = new SolidColorBrush(ground),
                BorderThickness = new Thickness(selected ? 1.5 : 1),
                Child = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children =
                {
                    new TextBlock { Text = "Aa", FontSize = 17, Foreground = new SolidColorBrush(ink), HorizontalAlignment = HorizontalAlignment.Center },
                    new Border { Width = 24, Height = 3, CornerRadius = new CornerRadius(1.5), Background = new SolidColorBrush(stroke), Margin = new Thickness(0, 2, 0, 0) },
                } },
            };
            if (selected) card.SetResourceReference(Border.BorderBrushProperty, "Ink"); else card.SetResourceReference(Border.BorderBrushProperty, "Hairline");
            var name = new TextBlock { Text = p.Name, FontSize = 11, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 4, 0, 0) };
            name.SetResourceReference(TextBlock.ForegroundProperty, selected ? "Ink" : "Muted");
            var button = Bare(new StackPanel { Margin = new Thickness(3, 0, 3, 6), Children = { card, name } });
            AutomationProperties.SetName(button, "Theme " + p.Name);
            AutomationProperties.SetAutomationId(button, "Theme-" + p.Name);
            var preset = p.Name;
            button.Click += (_, _) => ChangeTheme(x => { x.ThemePreset = preset; x.Accent = ""; });
            presets.Children.Add(button);
        }
        themeBody.Children.Add(presets);

        // Accent swatches, then the picker's door.
        var swatches = new UniformGrid { Columns = 9, Margin = new Thickness(0, 0, 0, 8) };
        foreach (var hex in Themes.Swatches)
        {
            var on = string.Equals(d.Accent, hex, StringComparison.OrdinalIgnoreCase);
            var dot = Swatch(new SolidColorBrush(C(Themes.Parse(hex)!.Value)), on);
            AutomationProperties.SetName(dot, "Accent " + hex);
            dot.Click += (_, _) => { pickerOpen = false; ChangeTheme(x => x.Accent = hex); };
            swatches.Children.Add(dot);
        }
        var rainbow = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 1) };
        foreach (var (h, at) in new[] { (0, 0.0), (60, 0.2), (120, 0.4), (200, 0.6), (270, 0.8), (330, 1.0) }) rainbow.GradientStops.Add(new GradientStop(C(Themes.FromHsv(h, 0.75, 0.95)), at));
        var custom = d.Accent.Length > 0 && !Themes.Swatches.Contains(d.Accent, StringComparer.OrdinalIgnoreCase);
        var any = Swatch(rainbow, custom || pickerOpen);
        AutomationProperties.SetName(any, "Any colour");
        AutomationProperties.SetAutomationId(any, "ThemeAnyColour");
        any.Click += (_, _) => { pickerOpen = !pickerOpen; FillThemePanel(); };
        swatches.Children.Add(any);
        themeBody.Children.Add(swatches);

        if (pickerOpen) themeBody.Children.Add(Picker(d.Accent));

        // The foot: back to how it came, and the rest in Settings.
        var foot = new DockPanel { Margin = new Thickness(0, 4, 0, 0) };
        var reset = FootButton("\uE72C", "Reset");
        AutomationProperties.SetName(reset, "Reset theme");
        reset.Click += (_, _) => { pickerOpen = false; ChangeTheme(x => { x.ThemePreset = "Ask"; x.Accent = ""; x.Look = LookChoice.System; }); };
        DockPanel.SetDock(reset, Dock.Right);
        foot.Children.Add(reset);
        var settings = FootButton("\uE713", "Appearance settings");
        settings.Click += (_, _) => { if (themePopup is not null) themePopup.IsOpen = false; OpenPage("search://settings/appearance"); };
        foot.Children.Add(settings);
        themeBody.Children.Add(foot);
    }

    /// <summary>A button with no look of its own: what it holds is the look.</summary>
    static Button Bare(UIElement content)
    {
        var b = new Button { Content = content, Focusable = false, Cursor = Cursors.Hand, Background = Brushes.Transparent, BorderThickness = new Thickness(0) };
        var template = new ControlTemplate(typeof(Button));
        var presenter = new FrameworkElementFactory(typeof(ContentPresenter));
        var box = new FrameworkElementFactory(typeof(Border));
        box.SetValue(Border.BackgroundProperty, Brushes.Transparent);
        box.AppendChild(presenter);
        template.VisualTree = box;
        b.Template = template;
        return b;
    }

    Button Swatch(Brush fill, bool on)
    {
        var g = new Grid { Width = 22, Height = 22 };
        var ring = new Ellipse { StrokeThickness = on ? 1.5 : 0 };
        ring.SetResourceReference(Shape.StrokeProperty, "Ink");
        g.Children.Add(ring);
        g.Children.Add(new Ellipse { Width = 16, Height = 16, Fill = fill });
        return Bare(g);
    }

    Button FootButton(string glyph, string text)
    {
        var icon = new TextBlock { Text = glyph, FontFamily = (FontFamily)FindResource("Glyphs"), FontSize = 12, Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center };
        var label = new TextBlock { Text = text, FontSize = 12.5, VerticalAlignment = VerticalAlignment.Center };
        icon.SetResourceReference(TextBlock.ForegroundProperty, "Muted");
        label.SetResourceReference(TextBlock.ForegroundProperty, "Ink");
        var b = Bare(new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(2, 6, 2, 2), Children = { icon, label } });
        AutomationProperties.SetName(b, text);
        return b;
    }

    /// <summary>Any colour: hue across, strength down (grey at the top), and its hex to read or type.</summary>
    FrameworkElement Picker(string accent)
    {
        const double W = 260, H = 104;
        var panel = new StackPanel { Margin = new Thickness(0, 0, 0, 8) };
        var hues = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0) };
        for (var i = 0; i <= 6; i++) hues.GradientStops.Add(new GradientStop(C(Themes.FromHsv(i * 60, 1, 0.92)), i / 6.0));
        var grey = (Color)FindResource("Card.Deep.Color");
        var fade = new LinearGradientBrush(Color.FromArgb(235, grey.R, grey.G, grey.B), Color.FromArgb(0, grey.R, grey.G, grey.B), 90);
        var thumb = new Ellipse { Width = 14, Height = 14, StrokeThickness = 2, Stroke = Brushes.White, Fill = Brushes.Transparent, IsHitTestVisible = false };
        var canvas = new Canvas { Width = W, Height = H, Background = Brushes.Transparent, ClipToBounds = true };
        canvas.Children.Add(new Rectangle { Width = W, Height = H, Fill = hues, IsHitTestVisible = false });
        canvas.Children.Add(new Rectangle { Width = W, Height = H, Fill = fade, IsHitTestVisible = false });
        canvas.Children.Add(thumb);
        pickerBox = new Border { CornerRadius = new CornerRadius(10), Height = H, Child = canvas, ClipToBounds = true };
        pickerBox.Clip = new RectangleGeometry(new Rect(0, 0, W, H), 10, 10);
        AutomationProperties.SetAutomationId(pickerBox, "ThemePicker");
        // Borders have no UIA peer: tell where the square is, for the test that presses in it.
        // After the popup has moved to fit its new height, not before.
        pickerBox.Loaded += (_, _) => Dispatcher.BeginInvoke(() =>
        {
            if (pickerBox is null || PresentationSource.FromVisual(pickerBox) is null) return;
            var at = pickerBox.PointToScreen(new Point(0, 0));
            var far = pickerBox.PointToScreen(new Point(W, H));
            App.Trace($"theme picker at {at.X:0},{at.Y:0},{far.X - at.X:0},{far.Y - at.Y:0}");
        }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);

        var hexBox = new TextBox { Text = accent.Length > 0 ? accent.ToUpperInvariant() : "", FontSize = 12, BorderThickness = new Thickness(0), Background = Brushes.Transparent, VerticalContentAlignment = VerticalAlignment.Center };
        hexBox.SetResourceReference(ForegroundProperty, "Ink");
        hexBox.SetResourceReference(TextBox.CaretBrushProperty, "Ink");
        AutomationProperties.SetAutomationId(hexBox, "ThemeHex");
        var chip = new Border { Width = 12, Height = 12, CornerRadius = new CornerRadius(3), Margin = new Thickness(0, 0, 8, 0), Background = Themes.Parse(accent) is { } a0 ? new SolidColorBrush(C(a0)) : Brushes.Transparent };

        void Place((byte R, byte G, byte B) c)
        {
            // Where a colour sits in the square, as near as its hue and strength allow.
            double r = c.R / 255.0, g = c.G / 255.0, b = c.B / 255.0, max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b));
            var delta = max - min;
            var hue = delta == 0 ? 0 : max == r ? 60 * (((g - b) / delta % 6 + 6) % 6) : max == g ? 60 * ((b - r) / delta + 2) : 60 * ((r - g) / delta + 4);
            var sat = max == 0 ? 0 : delta / max;
            Canvas.SetLeft(thumb, hue / 360 * W - 7);
            Canvas.SetTop(thumb, Math.Clamp((sat - 0.15) / 0.85, 0, 1) * H - 7);
        }
        (byte R, byte G, byte B) At(Point p) => Themes.FromHsv(Math.Clamp(p.X / W, 0, 1) * 360, 0.15 + 0.85 * Math.Clamp(p.Y / H, 0, 1), 0.9);
        if (Themes.Parse(accent) is { } now) Place(now); else { Canvas.SetLeft(thumb, W / 2 - 7); Canvas.SetTop(thumb, H / 2 - 7); }

        var dragging = false;
        void Show(Point p)
        {
            var c = At(p);
            Canvas.SetLeft(thumb, Math.Clamp(p.X, 0, W) - 7);
            Canvas.SetTop(thumb, Math.Clamp(p.Y, 0, H) - 7);
            hexBox.Text = Themes.Hex(c);
            chip.Background = new SolidColorBrush(C(c));
        }
        canvas.MouseLeftButtonDown += (_, e) => { dragging = true; canvas.CaptureMouse(); Show(e.GetPosition(canvas)); };
        canvas.MouseMove += (_, e) => { if (dragging) Show(e.GetPosition(canvas)); };
        canvas.MouseLeftButtonUp += (_, e) =>
        {
            if (!dragging) return;
            dragging = false;
            canvas.ReleaseMouseCapture();
            var hex = Themes.Hex(At(e.GetPosition(canvas)));
            ChangeTheme(x => x.Accent = hex);
        };
        hexBox.KeyDown += (_, e) =>
        {
            if (e.Key != Key.Enter) return;
            if (Themes.Parse(hexBox.Text) is { } typed) ChangeTheme(x => x.Accent = Themes.Hex(typed));
            e.Handled = true;
        };

        panel.Children.Add(pickerBox);
        var hexRow = new Border { CornerRadius = new CornerRadius(8), Margin = new Thickness(0, 8, 0, 0), Padding = new Thickness(10, 4, 10, 4) };
        hexRow.SetResourceReference(Border.BackgroundProperty, "Row.Tile");
        var dock = new DockPanel();
        dock.Children.Add(chip);
        dock.Children.Add(hexBox);
        hexRow.Child = dock;
        panel.Children.Add(hexRow);
        return panel;
    }

    /// <summary>Changes the theme: the old look is caught first, so it can be wiped away once the new one is in.</summary>
    void ChangeTheme(Action<PrefsData> change)
    {
        var before = (Shared.Prefs.Data.Look, Shared.Prefs.Data.ThemePreset, Shared.Prefs.Data.Accent);
        var probe = new PrefsData { Look = before.Look, ThemePreset = before.ThemePreset, Accent = before.Accent };
        change(probe);
        if ((probe.Look, probe.ThemePreset, probe.Accent) == before) { FillThemePanel(); return; }
        wipeFrom = (Moves || TestMotion) && Root.ActualWidth > 0 ? Snapshot() : null;
        Shared.Prefs.Update(change);
        App.Trace($"theme now {probe.Look} {probe.ThemePreset}{(probe.Accent.Length > 0 ? " " + probe.Accent : "")}");
    }

    /// <summary>After the palette changed: the orb and the panel take the new colours, and the wipe runs if one was caught.</summary>
    void ThemeApplied()
    {
        Ball.InvalidateVisual();
        PostToPages(PaletteMessage());
        if (themePopup?.IsOpen == true) FillThemePanel();
        if (wipeFrom is { } old)
        {
            wipeFrom = null;
            Dispatcher.BeginInvoke(() => StartWipe(old), System.Windows.Threading.DispatcherPriority.Loaded);
        }
    }

    // MARK: - the wipe

    BitmapSource? wipeFrom;
    WriteableBitmap? dust;
    uint[] dustPixels = [];
    DateTime wipeStart;
    bool wiping;
    const double WipeSeconds = 1.35;

    BitmapSource Snapshot()
    {
        var dpi = VisualTreeHelper.GetDpi(this);
        var rtb = new RenderTargetBitmap((int)Math.Ceiling(Root.ActualWidth * dpi.DpiScaleX), (int)Math.Ceiling(Root.ActualHeight * dpi.DpiScaleY), 96 * dpi.DpiScaleX, 96 * dpi.DpiScaleY, PixelFormats.Pbgra32);
        rtb.Render(Root);
        rtb.Freeze();
        return rtb;
    }

    void StartWipe(BitmapSource old)
    {
        WipeOld.Source = old;
        // The dust is drawn at half size, a dot per pixel: fine grain, cheap to draw.
        int w = Math.Max(1, (int)(Root.ActualWidth / 2)), h = Math.Max(1, (int)(Root.ActualHeight / 2));
        dust = new WriteableBitmap(w, h, 96, 96, PixelFormats.Pbgra32, null);
        dustPixels = new uint[w * h];
        WipeDust.Source = dust;
        Wipe.Visibility = Visibility.Visible;
        wipeStart = DateTime.UtcNow;
        if (!wiping) { wiping = true; CompositionTarget.Rendering += WipeFrame; }
        App.Trace("theme wipe started");
    }

    void WipeFrame(object? sender, EventArgs e)
    {
        var t = (DateTime.UtcNow - wipeStart).TotalSeconds / WipeSeconds;
        if (t >= 1 || dust is null)
        {
            CompositionTarget.Rendering -= WipeFrame;
            wiping = false;
            Wipe.Visibility = Visibility.Collapsed;
            WipeOld.Source = null; WipeDust.Source = null; dust = null;
            App.Trace("theme wipe done");
            return;
        }
        // Eased: it gathers, crosses, then settles out at the far corner.
        var eased = t < 0.5 ? 2 * t * t : 1 - Math.Pow(-2 * t + 2, 2) / 2;
        var front = -0.22 + 1.44 * eased;
        // The old look stays where the ribbon has not reached yet (toward the top right).
        var mask = new LinearGradientBrush { StartPoint = new Point(0, 1), EndPoint = new Point(1, 0) };
        mask.GradientStops.Add(new GradientStop(Colors.Transparent, 0));
        mask.GradientStops.Add(new GradientStop(Colors.Transparent, Math.Clamp(front - 0.01, 0, 1)));
        mask.GradientStops.Add(new GradientStop(Colors.Black, Math.Clamp(front + 0.05, 0, 1)));
        mask.GradientStops.Add(new GradientStop(Colors.Black, 1));
        WipeOld.OpacityMask = mask;
        PaintDust(front, t);
    }

    /// <summary>The ribbon: a band across the diagonal, thick in the middle and frayed at its edges, swaying as it goes.</summary>
    void PaintDust(double front, double t)
    {
        if (dust is null) return;
        int w = dust.PixelWidth, h = dust.PixelHeight;
        Array.Clear(dustPixels);
        var ink = (Color)FindResource("Ink.Color");
        var tone = Palette.Tint is { } tint
            ? Color.FromRgb((byte)((tint.R + ink.R) / 2), (byte)((tint.G + ink.G) / 2), (byte)((tint.B + ink.B) / 2))
            : ink;
        // It thins out as it leaves.
        var strength = t < 0.15 ? t / 0.15 : t > 0.8 ? (1 - t) / 0.2 : 1;
        const double width = 0.075;
        var seed = (uint)(t * 997) * 2654435761u;
        for (var y = 0; y < h; y++)
        {
            var fy = 1 - (double)y / h;
            // u = (x/w + fy) / 2: the rows' span where the band can be.
            int x0 = Math.Max(0, (int)((2 * (front - 3.2 * width) - fy) * w)), x1 = Math.Min(w - 1, (int)((2 * (front + 3.2 * width) - fy) * w));
            for (var x = x0; x <= x1; x++)
            {
                var fx = (double)x / w;
                var u = (fx + fy) / 2;
                var v = (fx - fy) / 2;
                // Its middle line sways, and its thickness breathes along its length, like smoke.
                var centre = front + 0.035 * Math.Sin(v * 9 + t * 5) + 0.02 * Math.Sin(v * 23 - t * 7);
                var thick = width * (0.75 + 0.35 * Math.Sin(v * 13 + t * 3));
                var dd = (u - centre) / thick;
                var density = Math.Exp(-dd * dd) * strength;
                if (density < 0.02) continue;
                var cloud = 0.6 + 0.4 * Math.Sin(fx * 41 + fy * 29 + t * 4) * Math.Sin(fx * 17 - fy * 37);
                var hash = (uint)(x * 73856093) ^ (uint)(y * 19349663) ^ seed;
                hash ^= hash >> 13; hash *= 0x5bd1e995; hash ^= hash >> 15;
                if ((hash & 1023) / 1023.0 > density * cloud) continue;
                var a = (byte)(200 * Math.Min(1, density + 0.3));
                dustPixels[y * w + x] = (uint)a << 24 | (uint)(tone.R * a / 255) << 16 | (uint)(tone.G * a / 255) << 8 | (uint)(tone.B * a / 255);
            }
        }
        dust.WritePixels(new Int32Rect(0, 0, w, h), dustPixels, w * 4, 0);
    }
}
