using Microsoft.Web.WebView2.Core;
using Search.Core;

namespace Search.App;

/// <summary>
/// The one engine every window's pages run in. Windows and little windows share it, so a page can move from a little
/// window into a window's row as it is, with nothing reloaded.
/// </summary>
static class WebEngine
{
    /// <summary>
    /// Scroll boxes inside pages get Edge's overlay bars (thin, over the content, fading), with Chromium's names for the same as a fallback.
    /// The page's own scrollbar is drawn by ScrollbarScript instead.
    /// </summary>
    const string ThinScrollbars = "--enable-features=msOverlayScrollbarWinStyle,msOverlayScrollbarWinStyleAnimation,OverlayScrollbar,FluentOverlayScrollbar";

    static Task<CoreWebView2Environment>? started;

    public static Task<CoreWebView2Environment> Get()
    {
        if (started is { IsFaulted: false, IsCanceled: false }) return started;
        return started = CoreWebView2Environment.CreateAsync(null, Store.File("Engine"),
            new CoreWebView2EnvironmentOptions { AreBrowserExtensionsEnabled = true, AdditionalBrowserArguments = $"{Proxy.Argument(Shared.Prefs.Data.ProxyMode, Shared.Prefs.Data.ProxyServer)} {ThinScrollbars}".Trim() });
    }
}
