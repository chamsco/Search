using System.Net;
using System.Text.Json;
using Microsoft.Web.WebView2.Core;
using Search.Core;

namespace Search.App;

/// <summary>
/// Search's own page for a page that never came (Search, Unreleased): the failure in a large two-tone heading,
/// the address that failed named under it with a hint for a local server or the internet, Try again and,
/// when there is a page behind it, Go back. Beside the words, Search's hatched mark with two dashed arcs round it.
/// It is written over the engine's error page, so the failed address stays the tab's entry: Reload and Back work as before.
/// Certificate problems keep the engine's page, which has its own way through.
/// </summary>
public static class ErrorPage
{
    public static bool Covers(CoreWebView2NavigationCompletedEventArgs e) =>
        !e.IsSuccess && e.HttpStatusCode == 0 && e.WebErrorStatus switch
        {
            CoreWebView2WebErrorStatus.OperationCanceled or CoreWebView2WebErrorStatus.ValidAuthenticationCredentialsRequired
                or CoreWebView2WebErrorStatus.ValidProxyAuthenticationRequired or CoreWebView2WebErrorStatus.CertificateCommonNameIsIncorrect
                or CoreWebView2WebErrorStatus.CertificateExpired or CoreWebView2WebErrorStatus.ClientCertificateContainsErrors
                or CoreWebView2WebErrorStatus.CertificateRevoked or CoreWebView2WebErrorStatus.CertificateIsInvalid => false,
            _ => true,
        };

    /// <summary>The words for a failure: the heading's two halves and the sentence under it.</summary>
    public static (string Lead, string Tail, string Line, string Hint) Words(CoreWebView2WebErrorStatus status, string url)
    {
        var host = Uri.TryCreate(url, UriKind.Absolute, out var u) ? u.Host : url;
        var local = Uri.TryCreate(url, UriKind.Absolute, out var lu) && Address.IsLocal(lu.Host);
        var (lead, rest, line) = status switch
        {
            CoreWebView2WebErrorStatus.HostNameNotResolved => ("Can't find", "this site.", $"Search couldn't find a server at {host}."),
            CoreWebView2WebErrorStatus.Timeout => ("Took too long", "to answer.", $"{host} didn't answer in time."),
            CoreWebView2WebErrorStatus.ConnectionAborted or CoreWebView2WebErrorStatus.ConnectionReset or CoreWebView2WebErrorStatus.Disconnected
                => ("Connection", "lost.", $"The connection to {host} was cut before the page came."),
            CoreWebView2WebErrorStatus.CannotConnect or CoreWebView2WebErrorStatus.ServerUnreachable
                => ("Can't reach", "this page.", $"{host} refused to connect."),
            CoreWebView2WebErrorStatus.RedirectFailed => ("Too many", "redirects.", $"{host} kept sending Search somewhere else."),
            _ => ("This page", "didn't load.", $"Search couldn't open {host}."),
        };
        var hint = local
            ? "It's a server on this PC or your network: check that it's running and listening on that port, then try again."
            : status == CoreWebView2WebErrorStatus.HostNameNotResolved
                ? "Check the address for a typo. If it's right, check your internet connection or VPN."
                : "Check your internet connection, VPN or proxy, then try again.";
        return (lead, rest, line, hint);
    }

    public static string Script(CoreWebView2WebErrorStatus status, string url, bool canGoBack, bool dark)
    {
        var (lead, rest, line, hint) = Words(status, url);
        string H(string s) => WebUtility.HtmlEncode(s);
        var ink = dark ? "#ededed" : "#171717";
        var muted = dark ? "#8f8f8f" : "#8c8c8c";
        var ground = dark ? "#1c1c1c" : "#ffffff";
        var card = dark ? "#262626" : "#f2f2f2";
        var html = $$"""
<!doctype html><html><head><meta charset="utf-8"><title>{{H(lead + " " + rest)}}</title>
<style>
html,body{margin:0;height:100%;background:{{ground}};color:{{ink}};font:15px/1.5 "Segoe UI Variable Text","Segoe UI",system-ui,sans-serif}
main{min-height:100%;display:flex;align-items:center;justify-content:center;gap:44px;padding:40px;box-sizing:border-box}
.mark{flex:none;width:132px;height:132px}
.words{max-width:460px}
h1{font:600 40px/1.1 "Segoe UI Variable Display","Segoe UI",system-ui,sans-serif;margin:0 0 14px;letter-spacing:-.5px}
h1 span{color:{{muted}}}
p{margin:0 0 8px}.hint{color:{{muted}};font-size:13.5px}
code{font:13px Consolas,monospace;background:{{card}};padding:1px 6px;border-radius:6px;word-break:break-all}
.row{display:flex;gap:10px;margin-top:22px}
button{font:inherit;font-size:13.5px;border:0;border-radius:9px;padding:8px 16px;cursor:pointer;background:{{card}};color:{{ink}}}
button.go{background:{{ink}};color:{{ground}}}
button:focus-visible{outline:2px solid {{muted}};outline-offset:2px}
</style></head><body><main>
<svg class="mark" viewBox="0 0 132 132" aria-hidden="true">
 <defs><pattern id="h" width="6" height="6" patternUnits="userSpaceOnUse" patternTransform="rotate(45)"><rect width="2.2" height="6" fill="{{muted}}" opacity=".55"/></pattern>
 <clipPath id="q"><path d="M66 30c22 0 36 2 36 36s-14 36-36 36-36-2-36-36 14-36 36-36z"/></clipPath></defs>
 <circle cx="66" cy="66" r="62" fill="none" stroke="{{muted}}" stroke-width="2" stroke-dasharray="3 7" stroke-linecap="round" opacity=".7"/>
 <circle cx="66" cy="66" r="50" fill="none" stroke="{{muted}}" stroke-width="2" stroke-dasharray="2 6" stroke-linecap="round" opacity=".45"/>
 <path d="M66 30c22 0 36 2 36 36s-14 36-36 36-36-2-36-36 14-36 36-36z" fill="{{card}}"/>
 <rect x="20" y="20" width="92" height="92" fill="url(#h)" clip-path="url(#q)"/>
</svg>
<div class="words">
 <h1>{{H(lead)}} <span>{{H(rest)}}</span></h1>
 <p>{{H(line)}}</p>
 <p class="hint">{{H(hint)}}</p>
 <p class="hint"><code>{{H(url)}}</code></p>
 <div class="row"><button class="go" id="again" aria-label="Try again">Try again</button>{{(canGoBack ? "<button id=\"back\" aria-label=\"Go back\">Go back</button>" : "")}}</div>
</div></main></body></html>
""";
        var js = $$"""
(() => {
  const html = {{JsonSerializer.Serialize(html)}};
  const url = {{JsonSerializer.Serialize(url)}};
  document.open(); document.write(html); document.close();
  document.getElementById('again').onclick = () => location.replace(url);
  const back = document.getElementById('back'); if (back) back.onclick = () => history.back();
  document.getElementById('again').focus();
  return 'shown';
})()
""";
        return js;
    }
}
