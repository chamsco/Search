namespace Search.Core;

/// <summary>The web engine that draws a tab's page.</summary>
public enum Renderer { Chromium, WebKit }

/// <summary>What you chose for a site: Auto lets Search pick.</summary>
public enum RendererChoice { Auto, Chromium, WebKit }

/// <summary>
/// Which engine a page opens in. A tab you switched by hand keeps its engine; otherwise the site's own choice
/// (Settings › Sites › Web engine) wins; otherwise Auto: the default engine, except on sites that need what only
/// Chromium has here (protected video and music, which WebKit on Windows cannot play).
/// </summary>
public static class Renderers
{
    /// <summary>Sites that only work with DRM (Widevine), which the Windows WebKit has none of. Matched by registrable domain.</summary>
    static readonly HashSet<string> NeedsChromium = new(StringComparer.Ordinal)
    {
        "netflix.com", "spotify.com", "disneyplus.com", "primevideo.com", "hulu.com", "max.com", "hbomax.com",
        "peacocktv.com", "paramountplus.com", "crunchyroll.com", "tidal.com", "deezer.com", "dazn.com", "canalplus.com",
        "mycanal.fr", "molotov.tv", "skyshowtime.com", "nowtv.com", "tv.apple.com", "music.apple.com", "music.amazon.com",
    };

    public static string Name(Renderer r) => r == Renderer.WebKit ? "WebKit" : "Chromium";

    /// <summary>The site a choice is kept under: its registrable domain ("" for anything that is not a web site).</summary>
    public static string SiteOf(string url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var u) && u.Scheme is "http" or "https" && u.Host.Length > 0 && !u.Host.EndsWith(".internal", StringComparison.OrdinalIgnoreCase)
            ? Registrable.Domain(u.Host) : "";

    /// <summary>A site Auto keeps on Chromium.</summary>
    public static bool WantsChromium(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var u) || u.Host.Length == 0) return false;
        var host = u.Host.ToLowerInvariant();
        return NeedsChromium.Contains(Registrable.Domain(host)) || NeedsChromium.Contains(host);
    }

    /// <param name="url">Where the tab is going.</param>
    /// <param name="tab">The engine you switched this tab to, if you did.</param>
    /// <param name="site">Your choice for the site.</param>
    /// <param name="fallback">The default engine (Settings).</param>
    /// <param name="webKitReady">WebKit is installed beside Search.</param>
    public static Renderer Resolve(string url, Renderer? tab, RendererChoice site, Renderer fallback, bool webKitReady)
    {
        // Search's own pages, and anything that is not a web site, are built on Chromium's features.
        if (!webKitReady || SiteOf(url ?? "").Length == 0) return Renderer.Chromium;
        if (tab is { } chosen) return chosen;
        return site switch
        {
            RendererChoice.Chromium => Renderer.Chromium,
            RendererChoice.WebKit => Renderer.WebKit,
            _ => WantsChromium(url) ? Renderer.Chromium : fallback,
        };
    }

    public static Renderer Other(Renderer r) => r == Renderer.WebKit ? Renderer.Chromium : Renderer.WebKit;
}

/// <summary>Your engine for each site (Settings › Sites › Web engine), kept by registrable domain.</summary>
public sealed class SiteRenderers
{
    const string FileName = "site-engines.json";

    public Dictionary<string, RendererChoice> Sites { get; set; } = [];

    public event Action? Changed;

    public static SiteRenderers Load() => Store.Read<SiteRenderers>(FileName) ?? new();

    public RendererChoice Get(string url) =>
        Renderers.SiteOf(url) is { Length: > 0 } site && Sites.TryGetValue(site, out var c) ? c : RendererChoice.Auto;

    /// <summary>Auto forgets the site.</summary>
    public void Set(string urlOrSite, RendererChoice choice)
    {
        var site = Renderers.SiteOf(urlOrSite.Contains("://") ? urlOrSite : "https://" + urlOrSite.Trim());
        if (site.Length == 0) return;
        if (choice == RendererChoice.Auto) { if (!Sites.Remove(site)) return; }
        else Sites[site] = choice;
        Save();
    }

    public IEnumerable<(string Site, RendererChoice Choice)> All() => Sites.OrderBy(s => s.Key, StringComparer.Ordinal).Select(s => (s.Key, s.Value));

    void Save() { Store.Write(FileName, this); Changed?.Invoke(); }
}
