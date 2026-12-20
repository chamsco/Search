using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using Search.App.WebKit;
using Search.Core;

namespace Search.App;

// Two engines, one tab at a time: Chromium (WebView2) or WebKit, chosen per tab by hand, per site in Settings, or by Auto.
// Switching a tab reloads its page in the other engine and takes the site's cookies along, so you stay signed in.
public partial class MainWindow
{
    static bool? webKitReady;
    /// <summary>WebKit is installed beside Search (the webkit folder) and loads.</summary>
    internal static bool WebKitReady => webKitReady ??= WK.Installed && WK.Load();

    /// <summary>The engine a tab's page belongs in now.</summary>
    Renderer EngineFor(Tab t) => EngineFor(t, t.Url);

    Renderer EngineFor(Tab t, string url) =>
        Renderers.Resolve(url, t.Chosen, Shared.SiteEngines.Get(url), Shared.Prefs.Data.DefaultRenderer, WebKitReady);

    /// <summary>Gives a tab its WebKit page.</summary>
    WebKitView WakeKit(Tab t)
    {
        var k = new WebKitView(StoreNameOf(t)) { Visibility = Visibility.Hidden, ZoomFactor = t.Zoom };
        t.Kit = k;
        t.Engine = Renderer.WebKit;
        Stage.Children.Add(k);
        void Focused(object? _, RoutedEventArgs __) { if ((DateTime.UtcNow - settled).TotalMilliseconds < 500) return; if (t != live && t.Kit == k && SplitOf(t) is { } own && live is not null && own.Holds(live.Id)) Select(t); }
        k.GotFocus += Focused;
        k.TitleChanged += () =>
        {
            t.Title = k.Title;
            history.Retitle(k.Source, k.Title);
            if (t == live) Title = $"{t.Label} - Search";
            SaveSoon();
        };
        k.SourceChanged += () =>
        {
            if (k.Source.Length > 0 && k.Source != "about:blank") t.Url = k.Source;
            UpdateDoors();
            SaveSoon();
        };
        k.LoadingChanged += () =>
        {
            t.Loading = k.IsLoading;
            if (!k.IsLoading && k.Source.Length > 0)
            {
                history.Record(k.Source, k.Title);
                _ = KitIcon(t, k);
            }
            UpdateDoors();
        };
        k.HistoryChanged += UpdateDoors;
        k.CloseRequested += () => Close(t);
        k.NewWindowRequested += url =>
        {
            var at = tabs.IndexOf(t);
            var n = new Tab { Url = url, Chosen = t.Chosen };
            tabs.Insert(at < 0 ? tabs.Count : at + 1, n);
            Select(n);
            SaveSoon();
        };
        k.Keys = key =>
        {
            if (PresentationSource.FromVisual(this) is not { } source) return false;
            var args = new KeyEventArgs(Keyboard.PrimaryDevice, source, Environment.TickCount, key) { RoutedEvent = Keyboard.PreviewKeyDownEvent };
            Window_PreviewKeyDown(this, args);
            return args.Handled;
        };
        t.Icon ??= CachedIcon(t.Url);
        if (!t.IsBlank) k.Navigate(t.Url);
        App.Trace($"engine: {t.Url} opens in WebKit");
        return k;
    }

    static readonly HttpClient iconClient = new() { Timeout = TimeSpan.FromSeconds(8) };

    /// <summary>WebKit's API has no favicon: the page says where its icon is, and Search fetches it.</summary>
    async Task KitIcon(Tab t, WebKitView k)
    {
        try
        {
            var raw = await k.ExecuteScriptAsync("(document.querySelector('link[rel~=\"icon\"]') || {}).href || (location.origin + '/favicon.ico')");
            var href = JsonSerializer.Deserialize<string>(raw);
            if (href is null || !Uri.TryCreate(href, UriKind.Absolute, out var u) || u.Scheme is not ("http" or "https")) return;
            using var answer = await iconClient.GetAsync(u);
            if (!answer.IsSuccessStatusCode || answer.Content.Headers.ContentType?.MediaType?.StartsWith("image/") != true) return;
            var bytes = await answer.Content.ReadAsByteArrayAsync();
            if (QuietDecode(bytes) is not { } image || t.Kit != k) return;
            t.Icon = image;
            if (Address.Host(t.Url) is { } host) try { File.WriteAllBytes(FaviconFile(host), bytes); } catch (IOException) { }
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or JsonException or NotSupportedException) { }
        catch (Exception e) { App.Log(e); }
    }

    /// <summary>An icon from a site may be anything: one that doesn't decode just leaves the letter, without a log entry.</summary>
    static System.Windows.Media.ImageSource? QuietDecode(byte[] bytes)
    {
        try
        {
            var image = new System.Windows.Media.Imaging.BitmapImage();
            image.BeginInit();
            image.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
            image.StreamSource = new MemoryStream(bytes);
            image.EndInit();
            image.Freeze();
            return image;
        }
        catch (Exception e) when (e is NotSupportedException or FileFormatException or System.Runtime.InteropServices.COMException or InvalidOperationException) { return null; }
    }

    /// <summary>Takes a tab's page away, whichever engine drew it.</summary>
    void DropPage(Tab t)
    {
        if (t.View is { } v) { Stage.Children.Remove(v); v.Dispose(); t.View = null; }
        if (t.Kit is { } k) { Stage.Children.Remove(k); k.Dispose(); t.Kit = null; }
    }

    /// <summary>One click (the mark on the tab, Ctrl+Shift+K): the tab's page reloads in the other engine, signed in as before.</summary>
    async Task SwitchEngine(Tab t, Renderer? to = null, bool byHand = true)
    {
        if (t.IsBlank || t.IsInternal) return;
        if (!WebKitReady) { App.Trace("engine: WebKit is not installed"); return; }
        var target = to ?? Renderers.Other(t.Engine);
        if (Renderers.Resolve(t.Url, target, RendererChoice.Auto, target, true) != target) return; // not a web site
        var was = t.Engine;
        if (byHand) t.Chosen = target;
        if (t.Asleep) { t.Engine = target; SaveSoon(); return; }
        if (was == target) return;
        var url = t.Url;
        try { await CarryCookies(t, was, target, url); } catch (Exception e) { App.Log(e); }
        DropPage(t);
        t.Engine = target;
        App.Trace($"engine: switched {url} from {was} to {target}");
        if (t == live || SplitOf(t) is not null && live is not null && SplitOf(live) == SplitOf(t)) ShowLive();
        SaveSoon();
    }

    /// <summary>Cookies waiting for a Chromium page to be made, to be set before it loads.</summary>
    readonly Dictionary<Tab, List<EngineCookie>> cookiesFor = [];

    async Task CarryCookies(Tab t, Renderer from, Renderer to, string url)
    {
        var site = Renderers.SiteOf(url);
        if (site.Length == 0) return;
        if (from == Renderer.Chromium && t.View?.CoreWebView2 is { } core)
        {
            var all = await core.CookieManager.GetCookiesAsync("");
            var mine = all.Select(c => new EngineCookie(c.Name, c.Value, c.Domain, c.Path, c.IsSession ? null : new DateTimeOffset(c.Expires.ToUniversalTime()),
                    c.IsHttpOnly, c.IsSecure, (int)c.SameSite)).Where(c => c.OnSite(site)).ToList();
            var n = WebKitCookies.Write(WebKitView.CookieFile(StoreNameOf(t)), mine);
            App.Trace($"engine: carried {n} cookie(s) for {site} to WebKit");
        }
        else if (from == Renderer.WebKit)
        {
            var mine = WebKitCookies.Read(WebKitView.CookieFile(StoreNameOf(t)), site);
            if (mine.Count > 0) cookiesFor[t] = mine;
            App.Trace($"engine: carrying {mine.Count} cookie(s) for {site} to Chromium");
        }
    }

    /// <summary>Sets cookies brought over from WebKit into a Chromium page that has not loaded yet.</summary>
    async Task SetCarriedCookies(Tab t, CoreWebView2 core)
    {
        if (!cookiesFor.Remove(t, out var list)) return;
        var set = 0;
        foreach (var c in list)
        {
            try
            {
                var k = core.CookieManager.CreateCookie(c.Name, c.Value, c.Domain, c.Path);
                k.IsHttpOnly = c.HttpOnly;
                k.IsSecure = c.Secure;
                // WebKit writes a cookie set without SameSite as None; Chromium refuses None without Secure, and takes such a cookie as Lax.
                k.SameSite = c.SameSite == EngineCookie.SameSiteNone && !c.Secure ? CoreWebView2CookieSameSiteKind.Lax : (CoreWebView2CookieSameSiteKind)Math.Clamp(c.SameSite, 0, 2);
                if (c.Expires is { } e) k.Expires = e.UtcDateTime;
                core.CookieManager.AddOrUpdateCookie(k);
                set++;
            }
            catch (Exception e) { App.Log(e); }
        }
        // Reading them back makes sure they are in before the page asks for itself.
        var now = await core.CookieManager.GetCookiesAsync("");
        App.Trace($"engine: set {set} cookie(s) from WebKit in Chromium ({now.Count} there now)");
    }

    // MARK: - what the page's buttons do, in either engine

    bool LiveCanGoBack => live?.Kit?.CanGoBack ?? live?.View?.CoreWebView2?.CanGoBack ?? false;
    bool LiveCanGoForward => live?.Kit?.CanGoForward ?? live?.View?.CoreWebView2?.CanGoForward ?? false;
    /// <summary>The live tab has a page either engine has made.</summary>
    bool LiveHasPage => live?.Kit is not null || live?.View?.CoreWebView2 is not null;

    void PageBack() { if (live?.Kit is { } k) k.GoBack(); else if (live?.View?.CoreWebView2 is { CanGoBack: true } c) c.GoBack(); }
    void PageForward() { if (live?.Kit is { } k) k.GoForward(); else if (live?.View?.CoreWebView2 is { CanGoForward: true } c) c.GoForward(); }
    void PageReload(bool fromOrigin = false)
    {
        if (live?.Kit is { } k) { k.Reload(fromOrigin); return; }
        var core = live?.View?.CoreWebView2;
        if (fromOrigin) core?.CallDevToolsProtocolMethodAsync("Page.reload", "{\"ignoreCache\":true}");
        else core?.Reload();
    }

    static IntPtr HandleOf(HwndHost? h) => h?.Handle ?? IntPtr.Zero;

    // MARK: - the mark on the tab, and the menus

    void EngineMark_Click(object sender, RoutedEventArgs e)
    {
        e.Handled = true;
        if ((sender as FrameworkElement)?.DataContext is not Tab t) return;
        if (t != live) Select(t);
        _ = SwitchEngine(t);
    }

    /// <summary>The tab menu's engine items: this tab now, and this site always.</summary>
    void AddEngineItems(ContextMenu menu, Tab t)
    {
        if (!WebKitReady || t.IsBlank || t.IsInternal || Renderers.SiteOf(t.Url) is not { Length: > 0 } site) return;
        var engine = new MenuItem { Header = "Web Engine" };
        foreach (var r in new[] { Renderer.Chromium, Renderer.WebKit })
        {
            var to = r;
            var it = new MenuItem { Header = "Open This Tab in " + Renderers.Name(r), IsCheckable = true, IsChecked = t.Engine == r };
            if (r == Renderers.Other(t.Engine)) it.InputGestureText = "Ctrl+Shift+K";
            it.Click += (_, _) => _ = SwitchEngine(t, to);
            engine.Items.Add(it);
        }
        engine.Items.Add(new Separator());
        var now = Shared.SiteEngines.Get(t.Url);
        foreach (var c in new[] { RendererChoice.Auto, RendererChoice.Chromium, RendererChoice.WebKit })
        {
            var choice = c;
            var label = c == RendererChoice.Auto ? $"Auto for {site} ({Renderers.Name(Renderers.Resolve(t.Url, null, RendererChoice.Auto, Shared.Prefs.Data.DefaultRenderer, true))})"
                : $"Always {Renderers.Name(c == RendererChoice.WebKit ? Renderer.WebKit : Renderer.Chromium)} for {site}";
            var it = new MenuItem { Header = label, IsCheckable = true, IsChecked = now == c };
            it.Click += (_, _) => SetSiteEngine(t.Url, choice);
            engine.Items.Add(it);
        }
        menu.Items.Add(engine);
    }

    /// <summary>Your choice for a site: its open tabs that you didn't switch by hand move to the engine it now gets.</summary>
    void SetSiteEngine(string urlOrSite, RendererChoice choice)
    {
        Shared.SiteEngines.Set(urlOrSite, choice);
        var site = Renderers.SiteOf(urlOrSite.Contains("://") ? urlOrSite : "https://" + urlOrSite.Trim());
        foreach (var o in Ordered().Where(o => o.Chosen is null && Renderers.SiteOf(o.Url) == site).ToList())
        {
            var want = EngineFor(o);
            if (o.Asleep) o.Engine = want;
            else if (want != o.Engine) _ = SwitchEngine(o, want, byHand: false);
        }
        PostToPages(EnginesMessage(), "settings");
    }

    object EnginesMessage() => new
    {
        type = "engines",
        installed = WebKitReady,
        webkitVersion = WebKitReady ? WK.Version : "",
        fallback = Shared.Prefs.Data.DefaultRenderer.ToString(),
        sites = Shared.SiteEngines.All().Select(s => new { site = s.Site, choice = s.Choice.ToString() }),
    };
}
