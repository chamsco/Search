using Search.Core;
using Xunit;

namespace Search.Core.Tests;

public class RendererTests : IDisposable
{
    readonly string dir = Path.Combine(Path.GetTempPath(), "search-eng-" + Guid.NewGuid().ToString("N")[..8]);
    readonly string old = Store.Root;
    public RendererTests() { Store.Root = dir; }
    public void Dispose() { Store.Root = old; try { Directory.Delete(dir, true); } catch { } }

    [Fact]
    public void AutoUsesTheDefault()
    {
        Assert.Equal(Renderer.Chromium, Renderers.Resolve("https://example.com/", null, RendererChoice.Auto, Renderer.Chromium, true));
        Assert.Equal(Renderer.WebKit, Renderers.Resolve("https://example.com/", null, RendererChoice.Auto, Renderer.WebKit, true));
    }

    [Fact]
    public void AutoKeepsDrmSitesOnChromium()
    {
        Assert.Equal(Renderer.Chromium, Renderers.Resolve("https://www.netflix.com/browse", null, RendererChoice.Auto, Renderer.WebKit, true));
        Assert.Equal(Renderer.Chromium, Renderers.Resolve("https://open.spotify.com/", null, RendererChoice.Auto, Renderer.WebKit, true));
        Assert.Equal(Renderer.Chromium, Renderers.Resolve("https://music.apple.com/", null, RendererChoice.Auto, Renderer.WebKit, true));
        Assert.Equal(Renderer.WebKit, Renderers.Resolve("https://www.apple.com/", null, RendererChoice.Auto, Renderer.WebKit, true));
    }

    [Fact]
    public void YourChoiceForTheSiteBeatsAuto() =>
        Assert.Equal(Renderer.WebKit, Renderers.Resolve("https://www.netflix.com/", null, RendererChoice.WebKit, Renderer.Chromium, true));

    [Fact]
    public void ATabSwitchedByHandBeatsTheSite() =>
        Assert.Equal(Renderer.Chromium, Renderers.Resolve("https://a.example.com/", Renderer.Chromium, RendererChoice.WebKit, Renderer.WebKit, true));

    [Fact]
    public void OwnPagesAndNonSitesStayOnChromium()
    {
        Assert.Equal(Renderer.Chromium, Renderers.Resolve("search://settings", Renderer.WebKit, RendererChoice.Auto, Renderer.WebKit, true));
        Assert.Equal(Renderer.Chromium, Renderers.Resolve("https://search.internal/settings.html", Renderer.WebKit, RendererChoice.Auto, Renderer.WebKit, true));
        Assert.Equal(Renderer.Chromium, Renderers.Resolve("about:blank", Renderer.WebKit, RendererChoice.Auto, Renderer.WebKit, true));
        Assert.Equal(Renderer.Chromium, Renderers.Resolve("file:///C:/a.html", Renderer.WebKit, RendererChoice.Auto, Renderer.WebKit, true));
    }

    [Fact]
    public void WithoutWebKitEverythingIsChromium() =>
        Assert.Equal(Renderer.Chromium, Renderers.Resolve("https://example.com/", Renderer.WebKit, RendererChoice.WebKit, Renderer.WebKit, false));

    [Fact]
    public void SiteChoicesAreKeptByRegistrableDomainAndAutoForgets()
    {
        var s = new SiteRenderers();
        s.Set("https://www.example.co.uk/a", RendererChoice.WebKit);
        var again = SiteRenderers.Load();
        Assert.Equal(RendererChoice.WebKit, again.Get("https://shop.example.co.uk/"));
        Assert.Equal(RendererChoice.Auto, again.Get("https://other.co.uk/"));
        again.Set("example.co.uk", RendererChoice.Auto);
        Assert.Empty(SiteRenderers.Load().Sites);
    }

    [Fact]
    public void CookiesRoundTripThroughWebKitsFile()
    {
        var file = Path.Combine(dir, "WebKit", "cookies.db");
        var later = DateTimeOffset.UtcNow.AddDays(3);
        var n = WebKitCookies.Write(file,
        [
            new("sid", "abc", ".example.com", "/", later, true, true, EngineCookie.SameSiteLax),
            new("pref", "1", "www.example.com", "/", null, false, false, EngineCookie.SameSiteNone),
            new("gone", "x", ".example.com", "/", DateTimeOffset.UtcNow.AddDays(-1), false, false, 0),
            new("other", "y", ".other.com", "/", later, false, false, 0),
        ]);
        Assert.Equal(3, n);
        var got = WebKitCookies.Read(file, "example.com").OrderBy(c => c.Name).ToList();
        Assert.Equal(["pref", "sid"], got.Select(c => c.Name));
        var sid = got[1];
        Assert.True(sid.HttpOnly && sid.Secure);
        Assert.Equal(EngineCookie.SameSiteLax, sid.SameSite);
        Assert.Equal(later.ToUnixTimeMilliseconds(), sid.Expires!.Value.ToUnixTimeMilliseconds());
        Assert.Null(got[0].Expires);
        // Written again, a cookie replaces itself rather than doubling.
        WebKitCookies.Write(file, [new("sid", "def", ".example.com", "/", later, true, true, 1)]);
        Assert.Equal("def", WebKitCookies.Read(file, "example.com").Single(c => c.Name == "sid").Value);
    }

    [Fact]
    public void ANewCookieFileHasWebKitsSchemaVersion()
    {
        var file = Path.Combine(dir, "v.db");
        WebKitCookies.Write(file, []);
        using var c = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={file};Pooling=False");
        c.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "PRAGMA user_version";
        Assert.Equal(2L, cmd.ExecuteScalar());
    }

    [Fact]
    public void ACookieBelongsToItsSite()
    {
        Assert.True(new EngineCookie("a", "", ".accounts.example.com", "/", null, false, false, 0).OnSite("example.com"));
        Assert.False(new EngineCookie("a", "", "notexample.com", "/", null, false, false, 0).OnSite("example.com"));
    }
}
