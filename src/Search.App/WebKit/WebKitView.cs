using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using Search.Core;

namespace Search.App.WebKit;

/// <summary>
/// A page drawn by WebKit, in a tab, the way WebView2 draws one with Chromium: WebKit's own window (WKView) hosted in WPF.
/// It does what a tab needs to be a tab: load, back and forward, reload, title and address, find, zoom, script, new windows.
/// </summary>
public sealed unsafe class WebKitView : HwndHost
{
    static IntPtr context;
    static readonly Dictionary<string, IntPtr> stores = [];

    /// <summary>WebKit's files for a store (a space with its own sign-ins, or the default).</summary>
    public static string DataDir(string? storeName) => Path.Combine(Store.Root, "WebKit", string.IsNullOrEmpty(storeName) ? "Default" : storeName);

    /// <summary>The SQLite file WebKit keeps the store's cookies in (see WebKitCookies).</summary>
    public static string CookieFile(string? storeName) => Path.Combine(DataDir(storeName), "cookies.db");

    static IntPtr StoreFor(string? storeName)
    {
        var key = storeName ?? "";
        if (stores.TryGetValue(key, out var s)) return s;
        var dir = DataDir(storeName);
        Directory.CreateDirectory(dir);
        var conf = WK.WKWebsiteDataStoreConfigurationCreate();
        void Set(delegate*<IntPtr, IntPtr, void> setter, string path) { var p = WK.Str(path); setter(conf, p); WK.WKRelease(p); }
        Set(&SetCookies, CookieFile(storeName));
        Set(&SetGeneral, dir);
        Set(&SetLocal, Path.Combine(dir, "LocalStorage"));
        Set(&SetIdb, Path.Combine(dir, "IndexedDB"));
        Set(&SetCache, Path.Combine(dir, "Cache"));
        Set(&SetCacheStorage, Path.Combine(dir, "CacheStorage"));
        Set(&SetWorkers, Path.Combine(dir, "ServiceWorkers"));
        s = WK.WKWebsiteDataStoreCreateWithConfiguration(conf);
        WK.WKRelease(conf);
        return stores[key] = s;
    }
    static void SetCookies(IntPtr c, IntPtr p) => WK.WKWebsiteDataStoreConfigurationSetCookieStorageFile(c, p);
    static void SetGeneral(IntPtr c, IntPtr p) => WK.WKWebsiteDataStoreConfigurationSetGeneralStorageDirectory(c, p);
    static void SetLocal(IntPtr c, IntPtr p) => WK.WKWebsiteDataStoreConfigurationSetLocalStorageDirectory(c, p);
    static void SetIdb(IntPtr c, IntPtr p) => WK.WKWebsiteDataStoreConfigurationSetIndexedDBDatabaseDirectory(c, p);
    static void SetCache(IntPtr c, IntPtr p) => WK.WKWebsiteDataStoreConfigurationSetNetworkCacheDirectory(c, p);
    static void SetCacheStorage(IntPtr c, IntPtr p) => WK.WKWebsiteDataStoreConfigurationSetCacheStorageDirectory(c, p);
    static void SetWorkers(IntPtr c, IntPtr p) => WK.WKWebsiteDataStoreConfigurationSetServiceWorkerRegistrationDirectory(c, p);

    readonly string? storeName;
    IntPtr view, page;
    GCHandle self;
    string? pending;
    double zoom = 1;

    public WebKitView(string? storeName) { this.storeName = storeName; }

    public string Title { get; private set; } = "";
    public string Source { get; private set; } = "";
    public bool IsLoading { get; private set; }
    public bool CanGoBack => page != IntPtr.Zero && WK.WKPageCanGoBack(page);
    public bool CanGoForward => page != IntPtr.Zero && WK.WKPageCanGoForward(page);
    public string UserAgent => page == IntPtr.Zero ? "" : WK.Take(WK.WKPageCopyUserAgent(page));

    public event Action? TitleChanged, SourceChanged, LoadingChanged, HistoryChanged, CloseRequested;
    /// <summary>The page asked for a window (a link with target=_blank, window.open): the address it wanted.</summary>
    public event Action<string>? NewWindowRequested;
    /// <summary>A key with Ctrl or Alt (or F5, F6, F11, F12) pressed in the page: the browser's to handle first. True when it did.</summary>
    public Func<Key, bool>? Keys;

    public double ZoomFactor
    {
        get => zoom;
        set { zoom = value; if (page != IntPtr.Zero) WK.WKPageSetPageZoomFactor(page, value); }
    }

    protected override HandleRef BuildWindowCore(HandleRef parent)
    {
        if (!WK.Load()) throw new InvalidOperationException("WebKit is not installed");
        if (context == IntPtr.Zero) { var cc = WK.WKContextConfigurationCreate(); context = WK.WKContextCreateWithConfiguration(cc); WK.WKRelease(cc); }
        var conf = WK.WKPageConfigurationCreate();
        var prefs = WK.WKPreferencesCreate();
        WK.WKPageConfigurationSetContext(conf, context);
        WK.WKPageConfigurationSetPreferences(conf, prefs);
        WK.WKPageConfigurationSetWebsiteDataStore(conf, StoreFor(storeName));
        // WebKit's window sits in one of Search's own: WPF hooks the window it hosts, and WebKit's must be left to WebKit.
        box = CreateWindowExW(0, "Static", "", WS_CHILD | WS_VISIBLE | WS_CLIPCHILDREN, 0, 0, 1, 1, parent.Handle, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
        view = WK.WKViewCreate(new WK.RECT(), conf, box);
        WK.WKRelease(prefs);
        WK.WKRelease(conf);
        WK.WKViewSetIsInWindow(view, true);
        page = WK.WKViewGetPage(view);
        self = GCHandle.Alloc(this);

        var state = new WK.StateClient { Version = 0, ClientInfo = GCHandle.ToIntPtr(self) };
        state.Callbacks[WK.StateClient.DidChangeIsLoading] = (long)(delegate* unmanaged<IntPtr, void>)&OnLoading;
        state.Callbacks[WK.StateClient.DidChangeTitle] = (long)(delegate* unmanaged<IntPtr, void>)&OnTitle;
        state.Callbacks[WK.StateClient.DidChangeActiveURL] = (long)(delegate* unmanaged<IntPtr, void>)&OnUrl;
        state.Callbacks[WK.StateClient.DidChangeCanGoBack] = (long)(delegate* unmanaged<IntPtr, void>)&OnHistory;
        state.Callbacks[WK.StateClient.DidChangeCanGoForward] = (long)(delegate* unmanaged<IntPtr, void>)&OnHistory;
        WK.WKPageSetPageStateClient(page, &state);

        var ui = new WK.UIClient { Version = 6, ClientInfo = GCHandle.ToIntPtr(self) };
        ui.Callbacks[WK.UIClient.Close] = (long)(delegate* unmanaged<IntPtr, IntPtr, void>)&OnClose;
        ui.Callbacks[WK.UIClient.CreateNewPage] = (long)(delegate* unmanaged<IntPtr, IntPtr, IntPtr, IntPtr, IntPtr, IntPtr>)&OnNewPage;
        WK.WKPageSetPageUIClient(page, &ui);

        // Sites tell Safari by "Version/N Safari/605.1.15" after the engine's own words; without it many serve a lesser page.
        var app = WK.Str($"Version/{WK.Version} Safari/605.1.15");
        WK.WKPageSetApplicationNameForUserAgent(page, app);
        WK.WKRelease(app);
        if (zoom != 1) WK.WKPageSetPageZoomFactor(page, zoom);

        kit = WK.WKViewGetWindow(view);
        if (pending is { } url) { pending = null; Load(url); }
        App.Trace($"webkit: view {kit} made for {(storeName ?? "default store")}, agent {UserAgent}");
        return new HandleRef(this, box);
    }

    protected override void DestroyWindowCore(HandleRef hwnd)
    {
        closed = true;
        // The order WebKit's own MiniBrowser goes in: the clients are taken away, the windows go (WebKit's with its parent),
        // and only then is the view let go, so nothing queued for WebKit's window finds it gone.
        if (page != IntPtr.Zero)
        {
            WK.WKPageSetPageStateClient(page, null);
            WK.WKPageSetPageUIClient(page, null);
            page = IntPtr.Zero;
        }
        kit = IntPtr.Zero;
        if (box != IntPtr.Zero) { DestroyWindow(box); box = IntPtr.Zero; }
        var v = view; view = IntPtr.Zero;
        var handle = self;
        Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.ApplicationIdle, () =>
        {
            if (v != IntPtr.Zero) WK.WKRelease(v);
            if (handle.IsAllocated) handle.Free();
        });
    }

    bool closed;
    IntPtr box, kit;

    const int WS_CHILD = 0x40000000, WS_VISIBLE = 0x10000000, WS_CLIPCHILDREN = 0x02000000;
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern IntPtr CreateWindowExW(int ex, string cls, string name, int style, int x, int y, int w, int h, IntPtr parent, IntPtr menu, IntPtr inst, IntPtr param);
    [DllImport("user32.dll")] static extern bool DestroyWindow(IntPtr hwnd);
    [DllImport("user32.dll")] static extern bool MoveWindow(IntPtr hwnd, int x, int y, int w, int h, bool repaint);

    /// <summary>WPF places the box; WebKit's window fills it.</summary>
    protected override void OnWindowPositionChanged(Rect rcBoundingBox)
    {
        base.OnWindowPositionChanged(rcBoundingBox);
        if (kit != IntPtr.Zero) MoveWindow(kit, 0, 0, Math.Max(1, (int)rcBoundingBox.Width), Math.Max(1, (int)rcBoundingBox.Height), true);
    }

    public void Navigate(string url) { if (page == IntPtr.Zero) pending = url; else Load(url); }
    void Load(string url) { Source = url; var u = WK.Url(url); WK.WKPageLoadURL(page, u); WK.WKRelease(u); }
    public void GoBack() { if (CanGoBack) WK.WKPageGoBack(page); }
    public void GoForward() { if (CanGoForward) WK.WKPageGoForward(page); }
    public void Reload(bool fromOrigin = false) { if (page == IntPtr.Zero) return; if (fromOrigin) WK.WKPageReloadFromOrigin(page); else WK.WKPageReload(page); }
    public void Stop() { if (page != IntPtr.Zero) WK.WKPageStopLoading(page); }

    /// <summary>Runs script in the page and answers JSON, as WebView2's ExecuteScriptAsync does ("null" when there is nothing).</summary>
    public Task<string> ExecuteScriptAsync(string script)
    {
        var done = new TaskCompletionSource<string>();
        if (page == IntPtr.Zero) { done.SetResult("null"); return done.Task; }
        // Everything comes back as one string: what JSON.stringify makes of the result.
        var wrapped = $"(() => {{ try {{ const r = (0, eval)({JsonSerializer.Serialize(script)}); return r === undefined ? 'null' : JSON.stringify(r); }} catch (e) {{ return 'null'; }} }})()";
        var s = WK.Str(wrapped);
        var handle = GCHandle.Alloc(done);
        WK.WKPageEvaluateJavaScriptInMainFrame(page, s, GCHandle.ToIntPtr(handle), &OnScript);
        WK.WKRelease(s);
        return done.Task;
    }

    [UnmanagedCallersOnly]
    static void OnScript(IntPtr result, IntPtr error, IntPtr context)
    {
        var handle = GCHandle.FromIntPtr(context);
        var done = (TaskCompletionSource<string>)handle.Target!;
        handle.Free();
        try { done.TrySetResult(result != IntPtr.Zero && WK.WKGetTypeID(result) == WK.WKStringGetTypeID() ? WK.Read(result) : "null"); }
        catch (Exception e) { done.TrySetException(e); }
    }

    static WebKitView? Of(IntPtr info) => info == IntPtr.Zero ? null : GCHandle.FromIntPtr(info).Target as WebKitView;

    [UnmanagedCallersOnly]
    static void OnLoading(IntPtr info) => Guard(info, v => { v.IsLoading = !v.IsLoading; v.LoadingChanged?.Invoke(); }); // WebKit says only when it changes

    [UnmanagedCallersOnly]
    static void OnTitle(IntPtr info) => Guard(info, v => { v.Title = WK.Take(WK.WKPageCopyTitle(v.page)); v.TitleChanged?.Invoke(); });

    [UnmanagedCallersOnly]
    static void OnUrl(IntPtr info) => Guard(info, v => { var u = WK.TakeUrl(WK.WKPageCopyActiveURL(v.page)); if (u.Length > 0) v.Source = u; v.SourceChanged?.Invoke(); });

    [UnmanagedCallersOnly]
    static void OnHistory(IntPtr info) => Guard(info, v => v.HistoryChanged?.Invoke());

    [UnmanagedCallersOnly]
    static void OnClose(IntPtr page, IntPtr info) => Guard(info, v => v.CloseRequested?.Invoke());

    /// <summary>The page wants a window: Search opens its address in a new WebKit tab instead, and gives WebKit no page (so window.opener is lost).</summary>
    [UnmanagedCallersOnly]
    static IntPtr OnNewPage(IntPtr page, IntPtr configuration, IntPtr action, IntPtr features, IntPtr info)
    {
        Guard(info, v =>
        {
            var request = WK.WKNavigationActionCopyRequest(action);
            if (request == IntPtr.Zero) return;
            var url = WK.TakeUrl(WK.WKURLRequestCopyURL(request));
            WK.WKRelease(request);
            if (url.Length > 0) v.Dispatcher.BeginInvoke(() => v.NewWindowRequested?.Invoke(url));
        });
        return IntPtr.Zero;
    }

    /// <summary>Nothing thrown in a callback may cross back into WebKit.</summary>
    static void Guard(IntPtr info, Action<WebKitView> act)
    {
        try { if (Of(info) is { page: not 0, closed: false } v) act(v); }
        catch (Exception e) { App.Log(e); }
    }

    // MARK: - keys and focus

    protected override bool TranslateAcceleratorCore(ref MSG msg, ModifierKeys modifiers)
    {
        const int WM_KEYDOWN = 0x100, WM_SYSKEYDOWN = 0x104;
        if (msg.message is WM_KEYDOWN or WM_SYSKEYDOWN && Keys is { } keys)
        {
            var key = KeyInterop.KeyFromVirtualKey((int)msg.wParam);
            var command = modifiers.HasFlag(ModifierKeys.Control) || modifiers.HasFlag(ModifierKeys.Alt)
                || key is Key.F3 or Key.F5 or Key.F6 or Key.F11 or Key.F12 or Key.BrowserBack or Key.BrowserForward;
            if (command && keys(key)) return true;
        }
        return base.TranslateAcceleratorCore(ref msg, modifiers);
    }

    [DllImport("user32.dll")] static extern IntPtr SetFocus(IntPtr hwnd);

    protected override void OnGotFocus(RoutedEventArgs e)
    {
        base.OnGotFocus(e);
        if (kit != IntPtr.Zero) SetFocus(kit);
    }

    protected override bool TabIntoCore(TraversalRequest request) { if (kit != IntPtr.Zero) SetFocus(kit); return true; }
}
