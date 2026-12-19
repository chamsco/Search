using System.IO;
using System.IO.Pipes;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Win32;
using Search.Core;

namespace Search.App;

public partial class App : Application
{
    public static Palette.Look Look { get; set; } = Palette.Look.System;

    protected override void OnStartup(StartupEventArgs e)
    {
        // Nothing a page does should take the whole browser down. What goes
        // wrong is written to %LOCALAPPDATA%\Search\crash.log and the window stays.
        DispatcherUnhandledException += (_, a) => { Log(a.Exception); a.Handled = true; };
        TaskScheduler.UnobservedTaskException += (_, a) => { Log(a.Exception); a.SetObserved(); };
        AppDomain.CurrentDomain.UnhandledException += (_, a) => Log(a.ExceptionObject as Exception);

        base.OnStartup(e);
        OverlayScroll.Register();
        SessionEnding += (_, _) => Quitting = true;

        // One Search per data folder: a second launch (a link from another app, the Start menu) hands its address to the first.
        var id = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Store.File("x").ToLowerInvariant())))[..16];
        var first0 = e.Args.FirstOrDefault(a => !a.StartsWith('-'));
        instance = new Mutex(true, "Search.Instance." + id, out var owner);
        if (!owner)
        {
            try
            {
                using var client = new NamedPipeClientStream(".", "Search.Pipe." + id, PipeDirection.Out);
                client.Connect(3000);
                using var w = new StreamWriter(client) { AutoFlush = true };
                w.WriteLine(first0 ?? "");
            }
            catch (Exception ex) { Log(ex); }
            Shutdown();
            return;
        }
        ShutdownMode = ShutdownMode.OnLastWindowClose;
        _ = Listen("Search.Pipe." + id);
        AgentControl.Start(Dispatcher); // search-cli (docs/CLI.md); answers only while Settings › General › Let agents control Search is on
        Palette.Apply(Resources, Look);
        SystemEvents.UserPreferenceChanged += (_, a) =>
        {
            if (a.Category == UserPreferenceCategory.General)
                Dispatcher.Invoke(() => Palette.Apply(Resources, Look));
        };
        // A link handed to Search on the command line (default browser, a file opened with it).
        var first = e.Args.FirstOrDefault(a => !a.StartsWith('-'));
        SyncNow(); // before a window reads its pins: what another PC changed is there from the first frame
        StartSync();
        Tray.Start();
        Exit += (_, _) => Tray.Stop();
        // A link from another app, with little windows on, opens in one and nothing else, as on the Mac.
        if (first is not null && Shared.Prefs.Data.LittleWindows && Uri.TryCreate(first, UriKind.Absolute, out var link) && link.Scheme is "http" or "https")
        {
            Trace("little: Search started by a link");
            Little.Open(link.AbsoluteUri);
            return;
        }
        OpenWindows(first);
    }

    /// <summary>
    /// Search's windows on screen: the one there is, brought forward, or, with none open (Search in the tray, or started
    /// by a link), the windows of last time, as at a launch.
    /// </summary>
    public static Search.App.MainWindow OpenWindows(string? open = null)
    {
        var all = Current.Windows.OfType<Search.App.MainWindow>().ToList();
        var shown = all.FirstOrDefault(w => w.IsActive) ?? all.FirstOrDefault();
        if (shown is not null)
        {
            if (shown.WindowState == WindowState.Minimized) shown.WindowState = WindowState.Normal;
            shown.Activate();
            if (open is not null) shown.OpenExternal(open);
            return shown;
        }
        var window = new Search.App.MainWindow(open);
        Current.MainWindow = window;
        window.Show();
        window.Activate();
        // The other windows that were open last time.
        foreach (var saved in Search.App.MainWindow.Remembered)
            new Search.App.MainWindow(null, true, saved.Profile, saved.Id).Show();
        return window;
    }

    /// <summary>Folder sync (Settings › General › Sync with your other PCs): a pass at launch, every half minute, when Search comes forward, and a moment after a setting or space changes.</summary>
    public static void SyncNow()
    {
        try { if (Shared.Sync.Config.On) { Shared.LastSync = Shared.Sync.Run(); Trace($"sync devices={Shared.LastSync.Devices} applied={Shared.LastSync.Applied} {Shared.LastSync.Problem}"); } }
        catch (Exception ex) { Log(ex); }
    }

    void StartSync()
    {
        var every = new DispatcherTimer { Interval = TimeSpan.FromSeconds(30) };
        every.Tick += (_, _) => SyncNow();
        every.Start();
        var soon = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
        soon.Tick += (_, _) => { soon.Stop(); SyncNow(); };
        void Later() { if (Shared.Sync.Config.On) { soon.Stop(); soon.Start(); } }
        Shared.Prefs.Changed += Later;
        Shared.Book.Changed += Later;
        Activated += (_, _) => Later();
    }

    static Mutex? instance;
    /// <summary>Set when the whole app is going away (an update, the system closing): windows keep their tabs for next time.</summary>
    public static bool Quitting { get; set; }

    async Task Listen(string name)
    {
        while (true)
        {
            try
            {
                await using var server = new NamedPipeServerStream(name, PipeDirection.In, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
                await server.WaitForConnectionAsync();
                using var reader = new StreamReader(server);
                var line = (await reader.ReadLineAsync())?.Trim() ?? "";
                await Dispatcher.InvokeAsync(() => Reached(line));
            }
            catch (Exception ex) { Log(ex); await Task.Delay(500); }
        }
    }

    /// <summary>Another launch said hello: show the window it would have made, with its address if it had one.</summary>
    void Reached(string url)
    {
        var window = Windows.OfType<MainWindow>().FirstOrDefault(w => w.IsActive) ?? Windows.OfType<MainWindow>().FirstOrDefault();
        if (window is not null && url.Length > 0) { window.OpenExternal(url); return; }
        // No window (Search in the tray): a link goes to a little window, as from any app; Search itself brings its windows back.
        if (url.Length > 0 && Shared.Prefs.Data.LittleWindows && Uri.TryCreate(url, UriKind.Absolute, out var link) && link.Scheme is "http" or "https") { Little.Open(link.AbsoluteUri); return; }
        OpenWindows(url.Length > 0 ? url : null);
    }

    /// <summary>A line in trace.log, for finding out what happened on a machine nobody can watch.</summary>
    public static void Trace(string line)
    {
        try { File.AppendAllText(Store.File("trace.log"), $"[{DateTime.Now:HH:mm:ss.fff}] {line}\n"); } catch { }
    }

    public static void Log(Exception? e)
    {
        if (e is null) return;
        try
        {
            var path = Store.File("crash.log");
            if (File.Exists(path) && new FileInfo(path).Length > 1_000_000) File.Delete(path);
            File.AppendAllText(path, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {Version.Current}\n{e}\n\n");
        }
        catch { /* the log is best effort */ }
    }
}
