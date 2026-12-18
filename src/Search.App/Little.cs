using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Threading;
using Search.Core;

namespace Search.App;

/// <summary>
/// Little windows (Little Arc): opened from anywhere with Ctrl+Alt+L, by a link from another app, or by Alt+Shift+click
/// on a link. They belong to no window, so they stay when windows close; ones left alone for Settings' hours close
/// themselves (their pages are in History). Open in moves the page into a space's row as it is.
/// </summary>
static class Little
{
    static readonly List<LittleWindow> open = [];
    static DispatcherTimer? sweep;
    static MainWindow? recent;

    public static int Count => open.Count;

    /// <summary>The window you were in last: its space is where a page goes by default, as on the Mac.</summary>
    public static void Noticed(MainWindow w) => recent = w;

    public static Space RecentSpace()
    {
        var w = recent is { IsLoaded: true } r ? r : Application.Current.Windows.OfType<MainWindow>().FirstOrDefault();
        return w?.CurrentSpace ?? Shared.Book.HomeOf(Spaces.PersonalId);
    }

    /// <summary>A little window with this page, or with its address field waiting when there is none.</summary>
    public static async void Open(string? url, Space? home = null)
    {
        try { await Make(url, home ?? RecentSpace()); }
        catch (Exception e) { App.Log(e); }
    }

    static async Task<LittleWindow?> Make(string? url, Space home, LittleWindow? beside = null)
    {
        var w = new LittleWindow(home);
        Place(w, beside);
        open.Add(w);
        w.Closed += (_, _) => { open.Remove(w); App.Trace($"little: closed, {open.Count} open"); };
        w.OpenInAsked += (lw, space) => _ = Promote(lw, space);
        w.NewWindowAsked = lw => Make(null, lw.Home, lw);
        w.Show();
        w.Activate();
        Native.SetForegroundWindow(new System.Windows.Interop.WindowInteropHelper(w).Handle);
        App.Trace($"little: shown at {w.Left:0},{w.Top:0} {w.Width:0}x{w.Height:0}, {open.Count} open");
        StartSweep();
        var environment = await WebEngine.Get();
        await w.Start(environment);
        if (url is not null) w.Go(url);
        else if (beside is null) w.AskAddress();
        return w;
    }

    /// <summary>On the screen under the pointer, at the right, a little down from the top; each next one a step further in.</summary>
    static void Place(LittleWindow w, LittleWindow? beside)
    {
        var d = Shared.Prefs.Data;
        var area = WorkAreaUnderPointer();
        w.WindowStartupLocation = WindowStartupLocation.Manual;
        w.Width = Math.Min(d.LittleWidth >= 320 ? d.LittleWidth : 480, area.Width - 40);
        w.Height = Math.Min(d.LittleHeight >= 260 ? d.LittleHeight : 720, area.Height - 40);
        var step = 28 * (beside is null ? open.Count(o => o.IsVisible) % 6 : 1);
        var left = (beside?.Left ?? area.Right - w.Width - 24) - step;
        var top = (beside?.Top ?? area.Top + 60) + step;
        w.Left = Math.Clamp(left, area.Left, area.Right - w.Width);
        w.Top = Math.Clamp(top, area.Top, Math.Max(area.Top, area.Bottom - w.Height));
    }

    /// <summary>The page goes into a space's row: the one you were last in, or the one chosen from the caret.</summary>
    static async Task Promote(LittleWindow w, Space? chosen)
    {
        try
        {
            var target = chosen ?? RecentSpace();
            var main = Application.Current.Windows.OfType<MainWindow>().FirstOrDefault(m => m == recent && m.ProfileOf == target.ProfileId)
                ?? Application.Current.Windows.OfType<MainWindow>().FirstOrDefault(m => m.ProfileOf == target.ProfileId);
            if (main is null)
            {
                main = target.ProfileId == Spaces.PersonalId ? App.OpenWindows() : new MainWindow(null, persistent: true, profile: target.ProfileId, window: Guid.NewGuid());
                if (!main.IsVisible) main.Show();
            }
            if (main.WindowState == WindowState.Minimized) main.WindowState = WindowState.Normal;
            await main.Adopt(w, target);
        }
        catch (Exception e) { App.Log(e); }
    }

    public static void CloseAll() { foreach (var w in open.ToList()) w.Close(); }

    /// <summary>Little windows left alone for Settings' hours close themselves.</summary>
    static void StartSweep()
    {
        if (sweep is not null) return;
        sweep = new DispatcherTimer { Interval = TimeSpan.FromMinutes(Environment.GetEnvironmentVariable("SEARCH_TEST_LITTLE_SWEEP") is { Length: > 0 } ? 0.05 : 5) };
        sweep.Tick += (_, _) => Sweep();
        sweep.Start();
    }

    static void Sweep()
    {
        var hours = Shared.Prefs.Data.LittleCloseHours;
        if (hours <= 0) return;
        // A test can make "left alone" seconds instead of hours.
        var limit = Environment.GetEnvironmentVariable("SEARCH_TEST_LITTLE_SWEEP") is { Length: > 0 } s && double.TryParse(s, out var sec) ? TimeSpan.FromSeconds(sec) : TimeSpan.FromHours(hours);
        foreach (var w in open.ToList())
            if (!w.IsActive && DateTime.UtcNow - w.LastUsed > limit) { App.Trace("little: left alone, closed"); w.Close(); }
    }

    // MARK: - the screen under the pointer

    [StructLayout(LayoutKind.Sequential)] struct Rect32 { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)] struct MonitorInfo { public int Size; public Rect32 Monitor, Work; public uint Flags; }
    [DllImport("user32.dll")] static extern IntPtr MonitorFromPoint(Native.CursorAt pt, uint flags);
    [DllImport("user32.dll")] static extern bool GetMonitorInfoW(IntPtr monitor, ref MonitorInfo info);
    [DllImport("shcore.dll")] static extern int GetDpiForMonitor(IntPtr monitor, int type, out uint x, out uint y);

    static Rect WorkAreaUnderPointer()
    {
        try
        {
            Native.GetCursorPos(out var at);
            var monitor = MonitorFromPoint(at, 2 /* nearest */);
            var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
            if (monitor != IntPtr.Zero && GetMonitorInfoW(monitor, ref info))
            {
                var scale = GetDpiForMonitor(monitor, 0, out var dx, out _) == 0 ? dx / 96.0 : 1;
                var r = info.Work;
                return new Rect(r.Left / scale, r.Top / scale, (r.Right - r.Left) / scale, (r.Bottom - r.Top) / scale);
            }
        }
        catch (Exception e) { App.Log(e); }
        return SystemParameters.WorkArea;
    }
}
