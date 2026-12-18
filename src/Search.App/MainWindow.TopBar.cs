using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;
using Search.Core;

namespace Search.App;

// The address over the page (issue #43): a frosted strip across the top of the page you are reading, the address in a
// pill at its centre, back, forward and reload at its left, Copy link and Screenshot at its right. Scrolling the page
// down minimises it (the buttons go, the pill shrinks and narrows, the strip thins), scrolling up or the pointer at the
// top edge brings it back. The strip is drawn by the page (TopBarScript), which reports how far it is minimised; the
// pill and buttons are this popup, drawn from that number.
public partial class MainWindow
{
    double barP;            // 0 = full, 1 = minimised, as the live page last said
    bool pillEditing;

    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr hWnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    static readonly IntPtr NotTopmost = new(-2);
    const uint NoSize = 0x1, NoMove = 0x2, NoActivate = 0x10;

    /// <summary>Settings › Appearance › Address over the page, in the column layout, on a page (not the new-tab field), outside full screen.</summary>
    bool TopBarWanted =>
        Shared.Prefs.Data.FrostedBar && !TopLayout && !fullScreen && !pageFullScreen && WindowState != WindowState.Minimized
        && live is { IsBlank: false, ShowsField: false } && live.View is { IsVisible: true };

    bool pageFullScreen;

    void InitTopBar()
    {
        Card.SizeChanged += (_, _) => PlaceTopBar();
        LocationChanged += (_, _) => PlaceTopBar();
        StateChanged += (_, _) => Dispatcher.BeginInvoke(PlaceTopBar, DispatcherPriority.Loaded);
        TopBarPopup.Opened += (_, _) => KeepBarUnderOthers();
        Activated += (_, _) => KeepBarUnderOthers();
        Deactivated += (_, _) => KeepBarUnderOthers();
    }

    /// <summary>
    /// A popup is a topmost window of its own; left so, the bar would float over every other app once ours is behind them.
    /// Owned and not topmost, it stays just above our window and goes behind others with it.
    /// </summary>
    void KeepBarUnderOthers()
    {
        if (TopBarPopup.Child is { } child && PresentationSource.FromVisual(child) is HwndSource src)
            SetWindowPos(src.Handle, NotTopmost, 0, 0, 0, 0, NoMove | NoSize | NoActivate);
    }

    /// <summary>Puts the bar over the live page (in Split View, the page you are in), or takes it away; tells every page whether its strip shows.</summary>
    void PlaceTopBar()
    {
        var want = TopBarWanted;
        if (want && live?.View is { } view)
        {
            Point at;
            try { at = view.TranslatePoint(new Point(0, 0), Card); } catch (InvalidOperationException) { want = false; at = default; }
            if (want)
            {
                TopBarRoot.Width = Math.Max(0, view.ActualWidth);
                // Nudge the offsets so the popup moves with the window even when the numbers are the same.
                TopBarPopup.HorizontalOffset = at.X + 0.01; TopBarPopup.HorizontalOffset = at.X;
                TopBarPopup.VerticalOffset = at.Y;
                FillPill();
                PaintBar();
            }
        }
        if (TopBarPopup.IsOpen != want)
        {
            TopBarPopup.IsOpen = want;
            App.Trace($"top bar {(want ? "shown" : "hidden")} (pill {PillSeen():0} px)");
        }
        SendBarState();
    }

    /// <summary>Each page learns whether it carries the strip (only the live one does) and in which look.</summary>
    void SendBarState()
    {
        var on = TopBarWanted;
        foreach (var t in Ordered())
            if (t.View?.CoreWebView2 is { } core) SendBarState(t, core, on && t == live);
    }

    void SendBarState(Tab t, CoreWebView2 core, bool on)
    {
        try { core.PostWebMessageAsJson(JsonSerializer.Serialize(new { type = "topbar.state", on, held = on && pillEditing, dark = Palette.IsDark })); }
        catch (Exception e) when (e is InvalidOperationException or COMException) { }
        if (!on && t == live) { barP = 0; PaintBar(); }
    }

    /// <summary>The pill's words: the site, then its path (dropped as the pill shrinks); the lock for a secure page, a warning for a plain one.</summary>
    void FillPill()
    {
        if (live is null || pillEditing) return;
        string host = live.Label, path = "";
        bool secure = true;
        if (Uri.TryCreate(live.Url, UriKind.Absolute, out var u) && u.Scheme is "http" or "https")
        {
            host = u.Host.StartsWith("www.", StringComparison.OrdinalIgnoreCase) ? u.Host[4..] : u.Host;
            path = u.PathAndQuery == "/" ? "" : u.PathAndQuery;
            secure = u.Scheme == "https";
        }
        if (PillHost.Text != host || PillPath.Text != path) App.Trace($"pill shows {live.Url}");
        PillHost.Text = host;
        PillPath.Text = path;
        PillLock.Text = secure ? "\uE72E" : "\uE7BA";
        PillLock.Foreground = (System.Windows.Media.Brush)FindResource(secure ? "Muted" : "Unsafe");
        PillLock.ToolTip = secure ? "Connection is secure" : "Not secure";
        AutomationProperties_SetName(Pill, live.Url);
    }

    /// <summary>The pill's width as drawn (its width times its scale), for the trace the UI test reads: a Grid has no automation peer to measure.</summary>
    double PillSeen() => Pill.Width * PillScale.ScaleX;

    static void AutomationProperties_SetName(DependencyObject o, string name) => System.Windows.Automation.AutomationProperties.SetName(o, name);

    /// <summary>Draws the pill and buttons for how far the bar is minimised: the buttons fade and slide out, the pill shrinks to 0.75 and narrows to 200, and rides up with the thinner strip.</summary>
    void PaintBar()
    {
        var a = pillEditing ? 0 : Math.Clamp(barP, 0, 1);
        var doors = 1 - Math.Clamp(a * 1.6, 0, 1);
        TopBarLeft.Opacity = TopBarRight.Opacity = doors;
        TopBarLeftSlide.X = -10 * a; TopBarRightSlide.X = 10 * a;
        TopBarLeft.IsHitTestVisible = TopBarRight.IsHitTestVisible = a < .5;
        var scale = 1 - (1 - TopBarScript.Compact) * a;
        PillScale.ScaleX = PillScale.ScaleY = scale;
        PillLift.Y = -(TopBarScript.Strip - TopBarScript.Mini) * a / 2;
        var room = Math.Max(120, TopBarRoot.Width - 220);
        Pill.Width = Math.Min(room, TopBarScript.PillWidth - (TopBarScript.PillWidth - TopBarScript.PillMin) * a);
        PillPath.Opacity = 1 - Math.Clamp(a * 2, 0, 1);
        PillPath.MaxWidth = 120 * (1 - a);
    }

    /// <summary>The live page says how far its bar is minimised, or says hello and is told whether to draw its strip. Any page can post; only the live one is heard.</summary>
    bool TopBarMessage(Tab tab, CoreWebView2 core, CoreWebView2WebMessageReceivedEventArgs e)
    {
        try
        {
            using var doc = JsonDocument.Parse(e.WebMessageAsJson);
            var m = doc.RootElement;
            if (m.ValueKind != JsonValueKind.Object || !m.TryGetProperty("type", out var ty) || ty.ValueKind != JsonValueKind.String) return false;
            switch (ty.GetString())
            {
                case "topbar.hello":
                    SendBarState(tab, core, TopBarWanted && tab == live);
                    return true;
                case "topbar":
                    if (tab != live || !m.TryGetProperty("p", out var pv) || pv.ValueKind != JsonValueKind.Number) return true;
                    var p = Math.Clamp(pv.GetDouble(), 0, 1);
                    var turned = (p == 0 || p == 1) && p != barP;
                    barP = p;
                    PaintBar();
                    if (turned) App.Trace($"top bar {(p == 1 ? "minimised" : "full")} (pill {PillSeen():0} px)");
                    return true;
                default: return false;
            }
        }
        catch (JsonException) { return false; }
    }

    /// <summary>A video or game asks for the whole screen: the bar steps aside until it is done.</summary>
    void OnPageFullScreen(Tab t, CoreWebView2 core)
    {
        if (t != live) return;
        pageFullScreen = core.ContainsFullScreenElement;
        PlaceTopBar();
    }

    // MARK: - editing the address in the pill

    void Pill_Click(object sender, MouseButtonEventArgs e)
    {
        e.Handled = true;
        BeginPillEditing();
    }

    /// <summary>The pill becomes a field holding the address, full size, with suggestions under it; Enter goes, Esc or a click away puts it back.</summary>
    bool BeginPillEditing()
    {
        if (!TopBarPopup.IsOpen || live is null) return false;
        EndEditing(false);
        pillEditing = true;
        live.Editing = true;
        PillText.Visibility = Visibility.Collapsed;
        PillField.Visibility = Visibility.Visible;
        PillField.Text = Address.Editable(live.Url);
        PaintBar();
        SendBarState();
        inlineField = PillField;
        InlinePopup.PlacementTarget = Pill;
        InlinePopup.HorizontalOffset = -40;
        InlineOffers.ItemsSource = null;
        FocusPopup(TopBarPopup, PillField);
        App.Trace("pill editing");
        return true;
    }

    void EndPillEditing()
    {
        if (!pillEditing) return;
        pillEditing = false;
        PillField.Visibility = Visibility.Collapsed;
        PillText.Visibility = Visibility.Visible;
        InlinePopup.HorizontalOffset = 0;
        FillPill();
        PaintBar();
        SendBarState();
        // The field took the keyboard by bringing the bar's own window forward; give it back to ours, but only if the bar
        // still has it: when editing ended because you went to another app, that app keeps it.
        if (!IsActive && TopBarPopup.Child is { } child && PresentationSource.FromVisual(child) is HwndSource src && GetForegroundWindow() == src.Handle) Activate();
    }

    void PillField_LostFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        // Clicking a suggestion moves focus into the popup first; let the click land.
        if (InlinePopup.IsMouseOver) return;
        EndEditing(false);
    }

    /// <summary>A script run without waiting for it: a page closed meanwhile fails it, which is no error worth a crash report.</summary>
    static void Quietly(Task task) => task.ContinueWith(t => _ = t.Exception, TaskContinuationOptions.OnlyOnFaulted);

    void BarCopy_Click(object sender, RoutedEventArgs e)
    {
        if (live is not { IsBlank: false } t) return;
        try { Clipboard.SetText(t.Url); } catch { return; }
        BarCopyDoor.Content = "\uE73E"; BarCopyDoor.ToolTip = "Address copied";
        var back = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.5) };
        back.Tick += (_, _) => { back.Stop(); BarCopyDoor.Content = "\uE8C8"; BarCopyDoor.ToolTip = "Copy address"; };
        back.Start();
        App.Trace("link copied");
    }
}
