using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using Search.Core;

namespace Search.App;

/// <summary>
/// Search in the tray, and its key from anywhere. A hidden window of Search's own hears the tray icon and the
/// system-wide shortcut for a little window (Settings › Keyboard › New Little Window, Ctrl+Alt+L at first).
/// With Settings › General › Keep Search in the tray on, closing the last window leaves Search running here.
/// </summary>
static class Tray
{
    const int WM_HOTKEY = 0x0312, WM_APP = 0x8000, TrayMessage = WM_APP + 1, WM_LBUTTONUP = 0x0202, WM_RBUTTONUP = 0x0205, WM_CONTEXTMENU = 0x007B;
    const int HotkeyId = 0x5EA1;
    static HwndSource? host;
    static int taskbarCreated;
    static bool iconShown;
    static IntPtr icon;
    static string? registered;

    public static void Start()
    {
        var p = new HwndSourceParameters("Search.Tray") { Width = 0, Height = 0, WindowStyle = 0 /* hidden, not a message-only window, so it hears the taskbar coming back */ };
        host = new HwndSource(p);
        host.AddHook(Hook);
        taskbarCreated = RegisterWindowMessageW("TaskbarCreated");
        Apply(first: true);
        Shared.Prefs.Changed += () => Apply(first: false);
        Shared.Shortcuts.Changed += RegisterKey;
        RegisterKey();
    }

    public static void Stop()
    {
        if (host is null) return;
        Hide();
        UnregisterHotKey(host.Handle, HotkeyId);
        host.Dispose();
        host = null;
    }

    /// <summary>The setting decides whether Search outlives its windows, and whether the icon shows.</summary>
    static void Apply(bool first)
    {
        var stay = Shared.Prefs.Data.StayInTray;
        Application.Current.ShutdownMode = stay ? ShutdownMode.OnExplicitShutdown : ShutdownMode.OnLastWindowClose;
        if (stay) Show(); else Hide();
        // Turned off with nothing open: nothing would ever close Search.
        if (!first && !stay && Application.Current.Windows.OfType<Window>().All(w => !w.IsVisible)) { App.Quitting = true; Application.Current.Shutdown(); }
    }

    // MARK: - the key

    static void RegisterKey()
    {
        if (host is null) return;
        var combo = Shared.Shortcuts.KeyFor("app.little");
        var text = combo?.ToString();
        if (text == registered) return;
        UnregisterHotKey(host.Handle, HotkeyId);
        registered = null;
        if (combo is null || VirtualKey(combo.Key) is not { } vk) { App.Trace("little: no key from anywhere"); return; }
        uint mods = 0x4000; // MOD_NOREPEAT
        if (combo.Alt) mods |= 0x1;
        if (combo.Ctrl) mods |= 0x2;
        if (combo.Shift) mods |= 0x4;
        if (RegisterHotKey(host.Handle, HotkeyId, mods, vk)) { registered = text; App.Trace($"little: {text} works from anywhere"); }
        else App.Trace($"little: {text} is taken by another app (error {Marshal.GetLastWin32Error()}); it works inside Search only");
    }

    static uint? VirtualKey(string name)
    {
        if (name.Length == 1 && char.IsLetterOrDigit(name[0])) return char.ToUpperInvariant(name[0]);
        if (name.Length is 2 or 3 && name[0] == 'F' && int.TryParse(name[1..], out var f) && f is >= 1 and <= 12) return (uint)(0x70 + f - 1);
        return name switch
        {
            "Space" => 0x20, "Enter" => 0x0D, "Tab" => 0x09, "Left" => 0x25, "Up" => 0x26, "Right" => 0x27, "Down" => 0x28,
            "," => 0xBC, "." => 0xBE, "=" => 0xBB, "-" => 0xBD, ";" => 0xBA, "/" => 0xBF, "`" => 0xC0, "[" => 0xDB, "\\" => 0xDC, "]" => 0xDD, "'" => 0xDE,
            _ => null,
        };
    }

    // MARK: - the icon

    static void Show()
    {
        if (iconShown || host is null) return;
        if (icon == IntPtr.Zero && Environment.ProcessPath is { } exe) ExtractIconExW(exe, 0, IntPtr.Zero, out icon, 1);
        var data = Data();
        data.Flags = 0x1 | 0x2 | 0x4; // message, icon, tip
        iconShown = Shell_NotifyIconW(0 /* add */, ref data);
        App.Trace("tray: icon " + (iconShown ? "shown" : "refused"));
    }

    static void Hide()
    {
        if (!iconShown) return;
        var data = Data();
        Shell_NotifyIconW(2 /* delete */, ref data);
        iconShown = false;
    }

    static NotifyIconData Data() => new()
    {
        Size = Marshal.SizeOf<NotifyIconData>(), Window = host!.Handle, Id = 1, CallbackMessage = TrayMessage, Icon = icon,
        Tip = $"Search — {Shared.Shortcuts.KeyFor("app.little")?.ToString() ?? "no key"} for a little window",
    };

    static IntPtr Hook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WM_HOTKEY && wParam.ToInt32() == HotkeyId) { App.Trace("little: key from anywhere"); Little.Open(null); handled = true; }
        else if (msg == TrayMessage)
        {
            var what = lParam.ToInt32() & 0xFFFF;
            if (what == WM_LBUTTONUP) App.OpenWindows();
            else if (what is WM_RBUTTONUP or WM_CONTEXTMENU) ShowMenu();
            handled = true;
        }
        else if (msg == taskbarCreated && taskbarCreated != 0) { iconShown = false; if (Shared.Prefs.Data.StayInTray) Show(); }
        return IntPtr.Zero;
    }

    static void ShowMenu()
    {
        if (host is not null) SetForegroundWindow(host.Handle);
        var menu = new ContextMenu { Placement = PlacementMode.MousePoint };
        MenuItem Item(string text, Action act, string? keys = null, bool enabled = true)
        {
            var m = new MenuItem { Header = text, InputGestureText = keys ?? "", IsEnabled = enabled };
            m.Click += (_, _) => act();
            return m;
        }
        menu.Items.Add(Item("Open Search", () => App.OpenWindows()));
        menu.Items.Add(Item("New Little Window", () => Little.Open(null), Shared.Shortcuts.KeyFor("app.little")?.ToString()));
        menu.Items.Add(Item("Close Little Windows", Little.CloseAll, enabled: Little.Count > 0));
        menu.Items.Add(new Separator());
        menu.Items.Add(Item("Quit Search", () => { App.Quitting = true; Application.Current.Shutdown(); }, Shared.Shortcuts.KeyFor("app.quit")?.ToString()));
        menu.IsOpen = true;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct NotifyIconData
    {
        public int Size; public IntPtr Window; public int Id; public int Flags; public int CallbackMessage; public IntPtr Icon;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Tip;
        public int State, StateMask;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string Info;
        public int TimeoutOrVersion;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string InfoTitle;
        public int InfoFlags; public Guid Item; public IntPtr BalloonIcon;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern bool Shell_NotifyIconW(int message, ref NotifyIconData data);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern uint ExtractIconExW(string file, int index, IntPtr large, out IntPtr small, uint count);
    [DllImport("user32.dll", SetLastError = true)] static extern bool RegisterHotKey(IntPtr hwnd, int id, uint mods, uint vk);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr hwnd, int id);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int RegisterWindowMessageW(string name);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr hwnd);
}
