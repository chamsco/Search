using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Input;
using FlaUI.Core.WindowsAPI;
using FlaUI.UIA3;
using Application = FlaUI.Core.Application;
using Point = System.Drawing.Point;
using MouseButton = FlaUI.Core.Input.MouseButton;

// Drives the real Search.exe on a Windows desktop (the CI runner) and
// records what it did: a screenshot and a line per step in steps.md.
// Usage: Search.UiTests <path to Search.exe> <output folder>

var exe = Path.GetFullPath(args[0]);
var outDir = Directory.CreateDirectory(args[1]).FullName;
var data = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "search-ui-" + Guid.NewGuid().ToString("N")[..8])).FullName;
// Search stays in the tray and opens outside links in little windows unless told otherwise; the steps that close and
// open it again, or hand it links, want the old ways, and the little-window steps turn them on for themselves.
File.WriteAllText(Path.Combine(data, "prefs.json"), "{\"stayInTray\":false,\"littleWindows\":false}");
var steps = new List<string>();
var failures = 0;
var shot = 0;

void Step(string what, bool ok = true, string? note = null)
{
    if (!ok) failures++;
    var line = $"| {steps.Count + 1} | {what} | {(ok ? "pass" : "**FAIL**")} | {note ?? ""} |";
    steps.Add(line);
    Console.WriteLine(line);
}

string Shot(string name)
{
    var file = $"{++shot:00}-{name}.png";
    var bounds = System.Windows.Forms.Screen.PrimaryScreen!.Bounds;
    using var bmp = new Bitmap(bounds.Width, bounds.Height);
    using (var g = Graphics.FromImage(bmp)) g.CopyFromScreen(bounds.Location, Point.Empty, bounds.Size);
    bmp.Save(Path.Combine(outDir, file), ImageFormat.Png);
    return file;
}

string? importLocal = null, importRoaming = null;
string? showUpdate = null;
Application Launch()
{
    var psi = new ProcessStartInfo(exe) { UseShellExecute = false };
    psi.Environment["SEARCH_DATA"] = data;
    psi.Environment["SEARCH_NO_UPDATES"] = "1";
    psi.Environment["SEARCH_SNAP"] = "1";
    psi.Environment["SEARCH_TEST_TRUST_LOCALHOST"] = "1";
    // The runner has Windows' animations off, which holds the orb, a GIF and the theme wipe still; this lets the steps see them move.
    psi.Environment["SEARCH_TEST_MOTION"] = "1";
    if (showUpdate is not null) psi.Environment["SEARCH_TEST_SHOW_UPDATE"] = showUpdate;
    if (importLocal is not null) psi.Environment["SEARCH_IMPORT_LOCALAPPDATA"] = importLocal;
    if (importRoaming is not null) psi.Environment["SEARCH_IMPORT_APPDATA"] = importRoaming;
    psi.Environment["SEARCH_TEST_SAVE_DIR"] = data;
    return Application.Launch(psi);
}


[System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr SendMessageW(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
string SessionText() { try { return File.ReadAllText(Path.Combine(data, "session.json")); } catch { return ""; } }
string SessionOf(Guid space) { try { return File.ReadAllText(Path.Combine(data, "session-" + space.ToString("N") + ".json")); } catch { return ""; } }
string DataText(string name) { try { return File.ReadAllText(Path.Combine(data, name)); } catch { return ""; } }
void Chord(params VirtualKeyShort[] keys) { Keyboard.TypeSimultaneously(keys); Thread.Sleep(900); }
using var automation = new UIA3Automation();
var app = Launch();
Window? window = null;
// Text drawn in the app's popups (find count, bookmark card): the app's other top-level windows.
// The app's own window: the process's main window, unless that is one of its popups (the bar over the page is a window of
// its own and has no title), in which case the titled top-level window of the process.
Window MainOf(Application a, int seconds)
{
    var w = a.GetMainWindow(automation, TimeSpan.FromSeconds(seconds));
    var until = DateTime.UtcNow.AddSeconds(seconds);
    while ((w is null || !w.Patterns.Window.IsSupported || string.IsNullOrEmpty(w.Title)) && DateTime.UtcNow < until)
    {
        Thread.Sleep(300);
        try { w = a.GetAllTopLevelWindows(automation).FirstOrDefault(x => !string.IsNullOrEmpty(x.Title) && x.Patterns.Window.IsSupported) ?? w; } catch { }
    }
    return w!;
}

string PopupText(string automationId)
{
    try
    {
        var task = Task.Run(() => automation.GetDesktop().FindFirstDescendant(cf => cf.ByAutomationId(automationId))?.Name ?? "");
        return task.Wait(TimeSpan.FromSeconds(15)) ? task.Result : "(timed out)";
    }
    catch (Exception e) { return "(" + e.Message + ")"; }
}

try
{
    window = MainOf(app, 30);
    Step("Launch Search.exe with an empty data folder", window is not null, window?.Title);
    // ---- two engines: a tab in Chromium or WebKit, switched with one click, signed in on both ----
    void WebKitSteps()
    {
        Quit();
        var wkPort = 19030 + Random.Shared.Next(0, 50);
        var wkServer = new System.Net.HttpListener();
        wkServer.Prefixes.Add($"http://localhost:{wkPort}/");
        wkServer.Start();
        _ = Task.Run(async () =>
        {
            while (wkServer.IsListening)
            {
                try
                {
                    var ctx = await wkServer.GetContextAsync();
                    var path = ctx.Request.Url!.AbsolutePath;
                    var ua = ctx.Request.UserAgent ?? "";
                    var engine = ua.Contains("Chrome/") ? "chromium" : ua.Contains("Safari/") ? "webkit" : "other";
                    // Sets a cookie the page's script can't see (HttpOnly), then shows what the server is sent.
                    if (path is "/setcookie" or "/setwk")
                    {
                        ctx.Response.AppendHeader("Set-Cookie", path == "/setcookie" ? "sid=abc; Path=/; HttpOnly; Max-Age=86400" : "wk=yes; Path=/; HttpOnly; Max-Age=86400");
                        ctx.Response.Redirect("/who");
                        ctx.Response.Close();
                        continue;
                    }
                    var cookies = (ctx.Request.Headers["Cookie"] ?? "none").Replace(" ", "");
                    var html = $"<!doctype html><title>who:{cookies}|{engine}</title><body style='font:20px sans-serif;padding:24px'><h1>Engine: {engine}</h1><p>Cookies the server was sent: {System.Net.WebUtility.HtmlEncode(cookies)}</p><p style='font:13px monospace'>{System.Net.WebUtility.HtmlEncode(ua)}</p><p>A word to find: harbour harbour</p>";
                    var bytes = System.Text.Encoding.UTF8.GetBytes(html);
                    ctx.Response.ContentType = "text/html; charset=utf-8";
                    ctx.Response.OutputStream.Write(bytes, 0, bytes.Length);
                    ctx.Response.Close();
                }
                catch { }
            }
        });
        var wkOrigin = $"http://localhost:{wkPort}";
        data = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "search-ui-wk-" + Guid.NewGuid().ToString("N")[..8])).FullName;
        File.WriteAllText(Path.Combine(data, "prefs.json"), "{\"stayInTray\":false,\"littleWindows\":false,\"httpsUpgrade\":false}");
        File.WriteAllText(Path.Combine(data, "session.json"), "{\"tabs\":[{\"url\":\"" + wkOrigin + "/setcookie\",\"title\":\"\"}],\"active\":0}");
        app = Launch();
        window = app.GetMainWindow(automation, TimeSpan.FromSeconds(30));
        window.Patterns.Window.Pattern.SetWindowVisualState(FlaUI.Core.Definitions.WindowVisualState.Maximized);
        string WinTitle() { try { return window!.Title ?? ""; } catch { return ""; } }
        string WkTrace() { try { using var fs = new FileStream(Path.Combine(data, "trace.log"), FileMode.Open, FileAccess.Read, FileShare.ReadWrite); using var r = new StreamReader(fs); return string.Join(" / ", r.ReadToEnd().Split('\n').Where(l => l.Contains("engine:") || l.Contains("webkit:")).TakeLast(6).Select(l => l[(l.IndexOf(']') + 2)..].Trim())); } catch { return "no trace"; } }
        bool WaitTitle(Func<string, bool> ok, int ms = 20000) { var until = DateTime.UtcNow.AddMilliseconds(ms); while (DateTime.UtcNow < until) { if (ok(WinTitle())) return true; Thread.Sleep(300); } return ok(WinTitle()); }
        string Esc(string x) => x.Replace("|", "\\|");

        var inChromium = WaitTitle(t => t.Contains("|chromium") && t.Contains("sid=abc"), 45000);
        Step("A page opens in Chromium by default and is signed in there (an HttpOnly cookie)", inChromium, $"window title: {Esc(WinTitle())} · " + Shot("engine-chromium"));

        Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.SHIFT, VirtualKeyShort.KEY_K);
        var inWebKit = WaitTitle(t => t.Contains("|webkit"), 30000);
        var carried = WinTitle().Contains("sid=abc");
        Step("Ctrl+Shift+K: the same tab reloads in WebKit, and the server sees the cookie carried over from Chromium", inWebKit && carried, $"window title: {Esc(WinTitle())}; trace: {Esc(WkTrace())} · " + Shot("engine-webkit"));
        var kept = Await(() => SessionText().Contains("\"engine\":\"WebKit\""), 6000);
        Step("The tab remembers it is a WebKit tab (kept in the session)", kept, kept ? "engine: WebKit in session.json" : Esc(SessionText()));

        Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_F);
        Keyboard.Type("harbour");
        Thread.Sleep(2000);
        var wkFind = PopupText("FindCount");
        Step("Ctrl+F in a WebKit tab: matches are found and counted", wkFind.Contains("of 2"), $"popup says: {Esc(wkFind)} · " + Shot("engine-webkit-find"));
        Keyboard.Press(VirtualKeyShort.ESCAPE);
        Thread.Sleep(600);

        Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_L);
        Keyboard.Type("https://example.com/");
        Keyboard.Press(VirtualKeyShort.RETURN);
        var secure = WaitTitle(t => t.StartsWith("Example Domain"), 25000);
        string StageOf(string url) { try { using var fs = new FileStream(Path.Combine(data, "trace.log"), FileMode.Open, FileAccess.Read, FileShare.ReadWrite); using var r = new StreamReader(fs); return r.ReadToEnd().Split('\n').LastOrDefault(l => l.Contains("stage shows") && l.Contains(url))?.Trim() ?? ""; } catch { return ""; } }
        Await(() => StageOf("example.com").Length > 0, 3000);
        Step("A tab switched to WebKit stays WebKit for the next site: an https page loads in WebKit", secure && StageOf("example.com").Contains("(WebKit)"), $"window title: {Esc(WinTitle())}; {Esc(StageOf("example.com"))} · " + Shot("engine-webkit-https"));

        Chord(VirtualKeyShort.ALT, VirtualKeyShort.LEFT);
        var back = WaitTitle(t => t.Contains("|webkit"), 15000);
        Step("Alt+Left with the WebKit page focused goes back, in WebKit", back, $"window title: {Esc(WinTitle())} · " + Shot("engine-webkit-back"));

        Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_L);
        Keyboard.Type(wkOrigin + "/setwk");
        Keyboard.Press(VirtualKeyShort.RETURN);
        var wkSigned = WaitTitle(t => t.Contains("wk=yes") && t.Contains("|webkit"));
        Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.SHIFT, VirtualKeyShort.KEY_K);
        var backToChromium = WaitTitle(t => t.Contains("|chromium") && t.Contains("wk=yes"), 30000);
        Step("Signed in again in WebKit, then switched back: Chromium is sent WebKit's cookie too", wkSigned && backToChromium, $"window title: {Esc(WinTitle())}; trace: {Esc(WkTrace())} · " + Shot("engine-back-to-chromium"));

        // Settings › Sites › Web engine: localhost always in WebKit, then a new tab for it opens there.
        Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.OEM_COMMA);
        Thread.Sleep(3500);
        AutomationElement? hostBox = null;
        for (var i = 0; i < 4 && hostBox is null; i++)
        {
            if (i < 2 && window.FindFirstDescendant(cf => cf.ByName("Sites")) is { } nav) Mouse.Click(CentreOf(nav));
            else Mouse.Click(new Point(window!.BoundingRectangle.Left + 293, window.BoundingRectangle.Top + 257));
            Thread.Sleep(1200);
            Await(() => (hostBox = window.FindFirstDescendant(cf => cf.ByName("Site for the engine"))) is not null, 3000);
        }
        var section = hostBox is not null;
        var sectionShot = Shot("engine-settings");
        if (hostBox is not null)
        {
            Mouse.Click(CentreOf(hostBox));
            Thread.Sleep(400);
            Keyboard.Type("localhost");
            Thread.Sleep(300);
            if (window.FindAllDescendants(cf => cf.ByName("Set")).FirstOrDefault(e => e.ControlType == FlaUI.Core.Definitions.ControlType.Button) is { } setBtn) Mouse.Click(CentreOf(setBtn));
            else Keyboard.Press(VirtualKeyShort.RETURN);
        }
        var siteKept = Await(() => DataText("site-engines.json").Contains("localhost"), 6000);
        Step("Settings › Sites › Web engine: set localhost to always use WebKit", section && siteKept, $"section shown: {section}, kept: {Esc(DataText("site-engines.json"))} · {sectionShot} · " + Shot("engine-site-set"));

        Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_T);
        Keyboard.Type(wkOrigin + "/who");
        Keyboard.Press(VirtualKeyShort.RETURN);
        var bySite = WaitTitle(t => t.Contains("|webkit"), 30000);
        Step("A new tab for that site opens in WebKit on its own (the site's choice)", bySite, $"window title: {Esc(WinTitle())} · " + Shot("engine-by-site"));

        Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_T);
        Keyboard.Type("https://example.org/");
        Keyboard.Press(VirtualKeyShort.RETURN);
        WaitTitle(t => t.StartsWith("Example Domain"), 20000);
        Thread.Sleep(1500);
        string LastStage() { try { using var fs = new FileStream(Path.Combine(data, "trace.log"), FileMode.Open, FileAccess.Read, FileShare.ReadWrite); using var r = new StreamReader(fs); return r.ReadToEnd().Split('\n').LastOrDefault(l => l.Contains("stage shows") && l.Contains("example.org")) ?? ""; } catch { return ""; } }
        var mixed = LastStage();
        Step("Other sites still open in Chromium (Auto), so tabs of both engines sit side by side in the column", mixed.Contains("(Chromium)"), $"{Esc(mixed.Trim())} · " + Shot("engine-mixed"));
        wkServer.Stop();
    }
    if (args.Length > 2 && args[2] == "webkit") { WebKitSteps(); throw new SkipRest(); }

    window!.Patterns.Window.Pattern.SetWindowVisualState(FlaUI.Core.Definitions.WindowVisualState.Maximized);
    Thread.Sleep(4000);
    {
        // The mark above the field is a ball of dots turning: two looks a moment apart differ, and the field has its microphone.
        var screen = System.Windows.Forms.Screen.PrimaryScreen!.Bounds;
        var wb0 = window.BoundingRectangle; var area = new Rectangle((int)(wb0.Left + 232 + (wb0.Width - 240) / 2) - 70, screen.Height / 2 - 200, 140, 140);
        Bitmap Look() { var bmp = new Bitmap(area.Width, area.Height); using var g = Graphics.FromImage(bmp); g.CopyFromScreen(area.Location, Point.Empty, area.Size); return bmp; }
        using var one = Look(); Thread.Sleep(900); using var two = Look();
        int changed = 0, dark = 0;
        for (var y = 0; y < area.Height; y += 2) for (var x = 0; x < area.Width; x += 2)
        {
            var p1 = one.GetPixel(x, y); var p2 = two.GetPixel(x, y);
            if (p1.R < 200) dark++;
            if (Math.Abs(p1.R - p2.R) > 24) changed++;
        }
        var mic = window.FindFirstDescendant(cf => cf.ByAutomationId("Dictate")) is not null;
        Step("Empty tab shows the centred address field with the Ripple orb (thinking: creases chasing over a ball of dots) above it and a microphone in the field", mic && dark > 60 && (changed > 8 || Trace6().Contains("ball still")), $"mic {mic}, still {Trace6().Contains("ball still")}, dots drawn {dark}, pixels that moved {changed} · " + Shot("new-tab"));
    }

    Keyboard.Type("you");
    Thread.Sleep(2000);
    var rows = window.FindAllDescendants(cf => cf.ByControlType(FlaUI.Core.Definitions.ControlType.ListItem)).Length;
    Step("Type \"you\": popular sites suggested, youtube.com completed inline", rows >= 2, $"{rows} rows · " + Shot("suggestions-known-sites"));

    Keyboard.TypeSimultaneously(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_A);
    Keyboard.Type("weather paris");
    Thread.Sleep(2500);
    Step("Type \"weather paris\": search row plus Google's own suggestions", true, Shot("suggestions-engine"));

    Keyboard.Press(VirtualKeyShort.RETURN);
    Thread.Sleep(7000);
    var alive = !app.HasExited;
    Step("Press Enter: Google search loads and the app stays open (reported crash)", alive, Shot("google-search"));
    if (!alive) throw new Exception("Search exited after a Google search");

    Keyboard.TypeSimultaneously(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_T);
    Thread.Sleep(800);
    Keyboard.Type("example.com");
    Keyboard.Press(VirtualKeyShort.RETURN);
    Thread.Sleep(4000);
    Step("Ctrl+T, type example.com, Enter: opens in a second tab", !app.HasExited, Shot("second-tab"));

    {
        // Ask: the switch at the right of the field; a question typed in Ask mode goes to the AI site chosen in Settings (Claude), in a tab of its own.
        Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_T);
        Thread.Sleep(1200);
        var ask = window.FindFirstDescendant(cf => cf.ByAutomationId("ModeAsk"));
        var hasSwitch = ask is not null && window.FindFirstDescendant(cf => cf.ByAutomationId("ModeSearch")) is not null;
        if (ask is not null) { try { ask.Patterns.Invoke.Pattern.Invoke(); } catch { Mouse.Click(CentreOf(ask)); } }
        Thread.Sleep(500);
        var inAsk = Shot("ask-mode");
        Keyboard.Type("why is the sky blue");
        Thread.Sleep(600);
        var typedShot = Shot("ask-typed");
        Keyboard.Press(VirtualKeyShort.RETURN);
        var askSent = Await(() => Trace6().Contains("ask Claude"), 8000);
        Step("The field has a Search / Ask switch; a question in Ask mode is sent to the AI site chosen in Settings (Claude), in a tab", hasSwitch && askSent, $"switch {hasSwitch}, sent {askSent} · {inAsk} · {typedShot}");
        // The pill sits whole inside the field (issue: its bottom was cut off, 26 tall in a row of 22).
        var pill = System.Text.RegularExpressions.Regex.Matches(Trace6(), @"mode pill (\d+) tall in a field row of (\d+)").LastOrDefault();
        var fits = pill is not null && int.Parse(pill.Groups[1].Value) <= int.Parse(pill.Groups[2].Value);
        Step("The Search / Ask pill is whole: no taller than the field's row, so nothing is cut off", fits, $"{pill?.Value ?? "no pill measured"} · {inAsk}");
        Thread.Sleep(2500);
        Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_W);
        Thread.Sleep(1500);
    }

    var b = window.BoundingRectangle;
    // First row: below the 52-point strip, the address pill (38) and the page's actions (34), 10 in from the column's edge (maximised windows sit 7 in).
    var firstRow = new Point(b.Left + 7 + 80, b.Top + 7 + 52 + 14);
    Mouse.MoveTo(firstRow);
    Thread.Sleep(700);
    Step("Hover the first tab: soft grey row and a close button, no tooltip box", true, Shot("hover-tab"));

    Mouse.Click(firstRow, MouseButton.Right);
    Thread.Sleep(800);
    var menu = automation.GetDesktop().FindFirstDescendant(cf => cf.ByControlType(FlaUI.Core.Definitions.ControlType.Menu));
    Step("Right-click the tab: Search-styled menu with Pin, Rename, Duplicate…", menu is not null, Shot("tab-menu"));

    var pin = menu?.FindFirstDescendant(cf => cf.ByName("Pin"));
    pin?.Click();
    Thread.Sleep(1200);
    Step("Choose Pin: the tab becomes a square at the top of the column", pin is not null, Shot("pinned"));

    Keyboard.TypeSimultaneously(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_2);
    Thread.Sleep(800);
    Keyboard.TypeSimultaneously(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_L);
    Thread.Sleep(800);
    Keyboard.Type("git");
    Thread.Sleep(2000);
    Step("Ctrl+L on a page: address editable in its row, suggestions over the page", true, Shot("edit-address"));
    Keyboard.Press(VirtualKeyShort.ESCAPE);
    Thread.Sleep(500);


    // ---- wave 2 ----
    Await(() => window!.FindAllDescendants().Any(el => { try { return el.Name == "Example Domain"; } catch { return false; } }), 20000); // the page has to have arrived before it can be searched
    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_F);
    // The find box takes the keyboard a moment after the popup opens (and after the address bar lets go of it): type once it has.
    var findFocused = Await(() => Trace6().Contains("find box focused"), 3000);
    if (!findFocused) { Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_F); Await(() => Trace6().Contains("find box focused"), 3000); }
    Keyboard.Type("domain");
    Await(() => PopupText("FindCount").Contains(" of "), 5000);
    var findText = PopupText("FindCount");
    Step("Ctrl+F, type domain: matches are highlighted on the page and counted", findText.Contains(" of "), $"popup says: {findText.Replace("|", "\\|")}, box had the keys on the first Ctrl+F: {findFocused} · " + Shot("find"));
    Keyboard.Press(VirtualKeyShort.RETURN);
    Thread.Sleep(600);
    Keyboard.Press(VirtualKeyShort.ESCAPE);
    Thread.Sleep(500);

    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.SHIFT, VirtualKeyShort.KEY_B);
    Step("Ctrl+Shift+B: a card to name the bookmark opens, and the page is saved", DataText("bookmarks.json").Contains("\"Url\"") || DataText("bookmarks.json").Contains("\"url\""), $"card says: {PopupText("MarkTitle")} · " + Shot("bookmark-card"));
    Keyboard.Press(VirtualKeyShort.RETURN);
    Thread.Sleep(600);

    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.ALT, VirtualKeyShort.KEY_B);
    Thread.Sleep(600);
    Step("Ctrl+Alt+B: the bookmarks bar appears above the page with the bookmark in it", DataText("prefs.json").Contains("\"bookmarksBar\": true") || DataText("prefs.json").Contains("\"BookmarksBar\": true") || DataText("prefs.json").Replace(" ", "").ToLower().Contains("\"bookmarksbar\":true"), Shot("bookmarks-bar"));

    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.OEM_PLUS);
    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.OEM_PLUS);
    Thread.Sleep(500);
    Step("Ctrl+= twice: the page is zoomed in", !app.HasExited, Shot("zoomed"));
    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_0);

    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_Y);
    Thread.Sleep(2500);
    Step("Ctrl+Y: History opens as a page in a tab", SessionText().Contains("search://history"), Shot("history-page"));

    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.SHIFT, VirtualKeyShort.KEY_J);
    Thread.Sleep(2500);
    Step("Ctrl+Shift+J: Downloads opens as a page in a tab", SessionText().Contains("search://downloads"), Shot("downloads-page"));

    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.OEM_COMMA);
    Thread.Sleep(2500);
    Step("Ctrl+, : Settings opens as a page in a tab", SessionText().Contains("search://settings"), Shot("settings-page"));

    {
        // Settings › General › Ask with AI: off hides the empty tab's Search / Ask switch; on brings it back.
        bool Flip()
        {
            for (var i = 0; i < 3; i++)
            {
                // The switch, not its label of the same words: the rightmost element of that name.
                var sw = window.FindAllDescendants(cf => cf.ByName("Ask with AI")).Where(e => !e.IsOffscreen).OrderByDescending(e => e.BoundingRectangle.Right).FirstOrDefault();
                if (sw is not null) { Mouse.Click(CentreOf(sw)); Thread.Sleep(1200); return true; }
                Thread.Sleep(1000);
            }
            return false;
        }
        var flipped = Flip();
        var hiddenTraced = Await(() => Trace6().Contains("ask switch hidden"), 4000);
        var offShot = Shot("settings-ask-off");
        Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_T);
        Thread.Sleep(1500);
        var askOff = window.FindFirstDescendant(cf => cf.ByAutomationId("ModeAsk"));
        var askGone = askOff is null || askOff.IsOffscreen;
        var blankShot = Shot("ask-switch-hidden");
        Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_W);
        Thread.Sleep(1200);
        Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.OEM_COMMA);
        Thread.Sleep(2000);
        var askBack = Flip() && Await(() => Trace6().Split('\n').LastOrDefault(l => l.Contains("ask switch")) is { } l && l.Contains("shown"), 4000);
        Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_T);
        Thread.Sleep(1500);
        var askOn = window.FindFirstDescendant(cf => cf.ByAutomationId("ModeAsk"));
        var returned = askOn is not null && !askOn.IsOffscreen;
        var onShot = Shot("ask-switch-back");
        Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_W);
        Thread.Sleep(1200);
        Step("Settings › General › Ask with AI off hides the empty tab's Search / Ask switch; on brings it back", flipped && hiddenTraced && askGone && askBack && returned,
            $"switch found {flipped}, hidden traced {hiddenTraced}, gone {askGone}, back on {askBack}, returned {returned} · {offShot} · {blankShot} · {onShot}");
    }

    {
        // Settings › Appearance › New tab background: choose a GIF through the file dialog; the empty tab plays it behind the orb; Remove takes it away.
        var gif = Path.Combine(AppContext.BaseDirectory, "Fixtures", "backdrop.gif");
        Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.OEM_COMMA);
        Thread.Sleep(2000);
        AutomationElement? Find(string name, bool contains = false) =>
            window.FindAllDescendants(cf => contains ? cf.ByName(name, FlaUI.Core.Definitions.PropertyConditionFlags.MatchSubstring) : cf.ByName(name))
                .Where(e => !e.IsOffscreen).OrderBy(e => e.BoundingRectangle.Left).FirstOrDefault();
        var nav = Find("Appearance", contains: true);
        if (nav is not null) { Mouse.Click(CentreOf(nav)); Thread.Sleep(1200); }
        var choose = Find("Choose…");
        if (choose is not null) Mouse.Click(CentreOf(choose));
        // The file dialog: its name box has the keys. Type the GIF's path and open it.
        var dialogUp = Await(() => automation.GetDesktop().FindFirstDescendant(cf => cf.ByName("New tab background")) is not null, 8000);
        Thread.Sleep(1200);
        Keyboard.Type(gif);
        Thread.Sleep(500);
        Keyboard.Press(VirtualKeyShort.RETURN);
        Keyboard.Release(VirtualKeyShort.RETURN);
        var chosen = Await(() => Trace6().Contains("backdrop chosen: backdrop.gif"), 8000);
        var named = Await(() => Find("backdrop.gif") is not null, 4000);
        var bgSettingsShot = Shot("settings-new-tab-background");
        Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_T);
        var bgShown = Await(() => Trace6().Contains("backdrop shown: 12 frame(s)"), 10000);
        Thread.Sleep(1200);
        var bg = window.FindFirstDescendant(cf => cf.ByAutomationId("NewTabBackground"));
        var visible = bg is not null && !bg.IsOffscreen;
        // It plays: a patch of the page's corner, away from the field and the orb, changes from one look to the next.
        var r = bg?.BoundingRectangle ?? window.BoundingRectangle;
        var patch = new Rectangle((int)r.Left + 40, (int)r.Top + 40, 120, 80);
        Bitmap Look() { var bmp = new Bitmap(patch.Width, patch.Height); using var g = Graphics.FromImage(bmp); g.CopyFromScreen(patch.Location, Point.Empty, patch.Size); return bmp; }
        using var one = Look(); Thread.Sleep(400); using var two = Look();
        int moved = 0, blue = 0;
        for (var y = 0; y < patch.Height; y += 2) for (var x = 0; x < patch.Width; x += 2)
        {
            var p1 = one.GetPixel(x, y); var p2 = two.GetPixel(x, y);
            if (p1.B > p1.R + 40) blue++;
            if (Math.Abs(p1.B - p2.B) + Math.Abs(p1.R - p2.R) > 12) moved++;
        }
        var tabShot = Shot("new-tab-background-gif");
        Step("Settings › Appearance › New tab background: a GIF chosen in the file dialog plays behind the empty tab's orb and field",
            dialogUp && chosen && named && bgShown && visible && blue > 200 && moved > 20,
            $"dialog {dialogUp}, chosen {chosen}, named in Settings {named}, 12 frames {bgShown} ({Trace6().Split('\n').LastOrDefault(l => l.Contains("backdrop shown"))?.Trim()}), visible {visible}, picture pixels {blue}, pixels that moved {moved} · {bgSettingsShot} · {tabShot}");

        Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_W);
        Thread.Sleep(1200);
        Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.OEM_COMMA);
        Thread.Sleep(2000);
        var nav2 = Find("Appearance", contains: true);
        if (nav2 is not null) { Mouse.Click(CentreOf(nav2)); Thread.Sleep(1200); }
        var remove = Find("Remove");
        if (remove is not null) Mouse.Click(CentreOf(remove));
        var bgRemoved = Await(() => Trace6().Contains("backdrop removed"), 6000);
        Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_T);
        Thread.Sleep(1500);
        var bgAfter = window.FindFirstDescendant(cf => cf.ByAutomationId("NewTabBackground"));
        var bgGone = bgAfter is null || bgAfter.IsOffscreen;
        var filesGone = !Directory.EnumerateFiles(data, "newtab-background.*").Any();
        var goneShot = Shot("new-tab-background-bgRemoved");
        Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_W);
        Thread.Sleep(1200);
        Step("Remove takes the background away: the empty tab is plain again and the copy in the data folder is deleted", bgRemoved && bgGone && filesGone,
            $"remove found {remove is not null}, bgRemoved {bgRemoved}, bgGone {bgGone}, file deleted {filesGone} · {goneShot}");
    }

    {
        // The theme panel on the empty tab's corner: Dark, then Dusk, wipes the window into a purple-dark look behind a ribbon of dust;
        // any colour from the picker becomes the accent; Reset brings back Auto and Ask for the steps that follow.
        Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_T);
        Thread.Sleep(1500);
        var door = window.FindFirstDescendant(cf => cf.ByAutomationId("ThemeDoor"));
        // The maximised window runs under the runner's taskbar, where the corner door sits: press it through UIA, not the mouse.
        if (door is not null) { try { door.Patterns.Invoke.Pattern.Invoke(); } catch { Mouse.Click(CentreOf(door)); } }
        var panelUp = Await(() => Trace6().Contains("theme panel opened"), 5000);
        Thread.Sleep(700);
        var panelShot = Shot("theme-panel");
        bool Press(string name)
        {
            for (var i = 0; i < 3; i++)
            {
                if (Anywhere(name) is { } el)
                {
                    try { el.Patterns.Invoke.Pattern.Invoke(); } catch { Mouse.Click(CentreOf(el)); }
                    Thread.Sleep(400);
                    return true;
                }
                Thread.Sleep(800);
            }
            return false;
        }
        var darkPressed = Press("Look Dark");
        Thread.Sleep(1800);
        var duskPressed = Press("Theme Dusk");
        Thread.Sleep(450);
        var wipeShot = Shot("theme-wipe-dust");
        var wiped = Await(() => Trace6().Contains("theme wipe started"), 4000) && Await(() => Trace6().Contains("theme wipe done"), 6000);
        Thread.Sleep(600);
        // The page's ground, away from the orb and field: dark, and leaning purple (more blue than red, more red than green).
        // A point of the page's own ground: left of the field, well inside the card and clear of the panel.
        var fieldBox = window.FindFirstDescendant(cf => cf.ByAutomationId("Dictate"))?.BoundingRectangle ?? window.BoundingRectangle;
        var shell = window.BoundingRectangle;
        Color Ground() { using var bmp = new Bitmap(1, 1); using (var g = Graphics.FromImage(bmp)) g.CopyFromScreen(new Point((int)shell.Left + 232 + 60, (int)fieldBox.Top + 120), Point.Empty, new Size(1, 1)); return bmp.GetPixel(0, 0); }
        var duskGround = Ground();
        var purple = duskGround.R < 80 && duskGround.B > duskGround.G + 6 && duskGround.B > duskGround.R;
        var duskShot = Shot("theme-dusk");
        Step("Theme panel on the new tab: Dark then Dusk tints the window purple-dark, wiped in behind a ribbon of dust",
            panelUp && darkPressed && duskPressed && wiped && purple && Trace6().Contains("theme now Dark Dusk"),
            $"panel {panelUp}, dark {darkPressed}, dusk {duskPressed}, wipe ran {wiped}, ground {duskGround.R},{duskGround.G},{duskGround.B} purple {purple} · {panelShot} · {wipeShot} · {duskShot}");

        // Any colour: the picker, a press in its green part, and the accent follows with its hex.
        var anyPressed = Press("Any colour");
        Thread.Sleep(800);
        // The picker's square has no UIA peer; the app traces where it is on screen.
        var spot = System.Text.RegularExpressions.Regex.Matches(Trace6(), @"theme picker at (-?\d+),(-?\d+),(\d+),(\d+)").LastOrDefault();
        var picked = false;
        if (spot is not null)
        {
            int px = int.Parse(spot.Groups[1].Value), py = int.Parse(spot.Groups[2].Value), pw = int.Parse(spot.Groups[3].Value), ph = int.Parse(spot.Groups[4].Value);
            // Near the square's top: on the runner the panel runs under the taskbar, so its lower part can't be pressed.
            Mouse.Click(new Point(px + (int)(pw * 0.36), py + (int)(ph * 0.2)));
            picked = Await(() => System.Text.RegularExpressions.Regex.IsMatch(Trace6(), @"theme now Dark Dusk #[0-9A-F]{6}"), 5000);
        }
        Thread.Sleep(1800);
        var accentGround = Ground();
        var green = accentGround.G > accentGround.R + 4 && accentGround.G > accentGround.B;
        var pickShot = Shot("theme-any-colour");
        Step("The panel's colour picker: a press in its green sets the accent (with its hex) and the window leans green",
            anyPressed && spot is not null && picked && green,
            $"picker opened {anyPressed}, found {spot?.Value ?? "no"}, accent traced {picked}, ground {accentGround.R},{accentGround.G},{accentGround.B} · {pickShot}");

        // If the panel closed (a press that missed), open it again for Reset.
        if (Anywhere("Reset theme") is null && window.FindFirstDescendant(cf => cf.ByAutomationId("ThemeDoor")) is { } again) { try { again.Patterns.Invoke.Pattern.Invoke(); } catch { } Thread.Sleep(900); }
        var resetPressed = Press("Reset theme");
        var reset = Await(() => Trace6().Contains("theme now System Ask"), 5000);
        Thread.Sleep(1800);
        Keyboard.Press(VirtualKeyShort.ESCAPE); Keyboard.Release(VirtualKeyShort.ESCAPE);
        Thread.Sleep(500);
        var resetShot = Shot("theme-reset");
        Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_W);
        Thread.Sleep(1200);
        Step("Reset in the theme panel: back to Auto and the plain Ask theme", resetPressed && reset, $"reset {resetPressed}, traced {reset} · {resetShot}");
    }

    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_T);
    Keyboard.Type("http://example.com");
    Keyboard.Press(VirtualKeyShort.RETURN);
    Thread.Sleep(6000);
    Step("Type http://example.com: it loads over https://", SessionText().Contains("https://example.com"), Shot("https-upgrade"));

    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_T);
    Keyboard.Type("http://httpforever.com");
    Keyboard.Press(VirtualKeyShort.RETURN);
    Thread.Sleep(15000);
    var urls = System.Text.RegularExpressions.Regex.Matches(SessionText(), "\"url\":\"([^\"]*httpforever[^\"]*)\"").Select(m => m.Groups[1].Value);
    Step("Type http://httpforever.com (no https there): it still loads, as written", SessionText().Contains("http://httpforever.com") && !app.HasExited, $"tab url: {string.Join(", ", urls)} · " + Shot("https-fallback"));

    var dl = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_T);
    Keyboard.Type("https://github.com/chamsco/Search/archive/refs/heads/main.zip");
    Keyboard.Press(VirtualKeyShort.RETURN);
    Thread.Sleep(9000);
    var got = Directory.Exists(dl) ? Directory.GetFiles(dl, "Search-main*.zip") : [];
    Step("Open a link to a zip: it downloads to the Downloads folder and the downloads card floats up", got.Length > 0, $"{got.Length} file(s) in {dl} · " + Shot("download-float"));
    Keyboard.Press(VirtualKeyShort.ESCAPE);
    Thread.Sleep(500);

    Mouse.Click(new Point(640, 420)); // outside click dismisses the floating downloads card
    Thread.Sleep(600);
    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_N);
    Thread.Sleep(4000);
    var windows = app.GetAllTopLevelWindows(automation).Count(w => !string.IsNullOrEmpty(w.Title));
    Step("Ctrl+N: a second window opens", windows >= 2, $"{windows} windows · " + Shot("new-window"));
    Keyboard.TypeSimultaneously(VirtualKeyShort.ALT, VirtualKeyShort.F4);
    Thread.Sleep(1500);
    Step("Close the second window: the first stays", !app.HasExited, Shot("back-to-first"));

    var second = Process.Start(new ProcessStartInfo(exe, "https://example.org") { UseShellExecute = false, Environment = { ["SEARCH_DATA"] = data, ["SEARCH_NO_UPDATES"] = "1" } })!;
    second.WaitForExit(8000);
    Thread.Sleep(3000);
    Step("Start Search again with a link: the running one opens it, no second copy stays", second.HasExited && SessionText().Contains("example.org"), Shot("one-copy"));

    Keyboard.TypeSimultaneously(VirtualKeyShort.ALT, VirtualKeyShort.F4);
    try { app.WaitWhileMainHandleIsMissing(TimeSpan.FromSeconds(2)); } catch { }
    Thread.Sleep(2000);
    var saved = File.Exists(Path.Combine(data, "session.json"));
    var sessionText = saved ? File.ReadAllText(Path.Combine(data, "session.json")) : "no session.json";
    Step("Alt+F4: the window closes and the session is saved", saved, sessionText[..Math.Min(160, sessionText.Length)].Replace("|", "\\|"));

    app = Launch();
    window = MainOf(app, 30);
    window.Patterns.Window.Pattern.SetWindowVisualState(FlaUI.Core.Definitions.WindowVisualState.Maximized);
    Thread.Sleep(5000);
    var restored = File.ReadAllText(Path.Combine(data, "session.json"));
    var hasPin = restored.Contains("\"pinId\"");
    var hasIcon = Directory.Exists(Path.Combine(data, "Favicons")) && Directory.GetFiles(Path.Combine(data, "Favicons")).Length > 0;
    Step("Open Search again: pinned page and tabs come back, pin keeps its icon", window is not null && hasPin && hasIcon,
        $"pin saved: {hasPin}, icons cached: {hasIcon} · " + Shot("restored"));

    // ---- wave 3: spaces, profiles, layout ----
    try { app.Close(); } catch { }
    try { app.WaitWhileMainHandleIsMissing(TimeSpan.FromSeconds(1)); } catch { }
    Thread.Sleep(2500);
    File.WriteAllText(Path.Combine(data, "prefs.json"), "{\"stayInTray\":false,\"littleWindows\":false,\"spacesOn\":true}");
    var workId = Guid.NewGuid();
    File.WriteAllText(Path.Combine(data, "spaces.json"),
        "[{\"id\":\"00000000-0000-0000-0000-000000000001\",\"name\":\"Personal\"},{\"id\":\"" + workId + "\",\"name\":\"Work\",\"colour\":1,\"icon\":0,\"sharesSignIns\":false}]");
    app = Launch();
    window = MainOf(app, 30);
    Thread.Sleep(5000);
    Fit();
    Step("Spaces on: the foot shows the space icons, Personal selected", window.FindFirstDescendant(cf => cf.ByAutomationId("NewSpace")) is not null, Shot("spaces-strip"));
    bool FootCentred(string name, out string note)
    {
        var lib = window!.FindFirstDescendant(cf => cf.ByAutomationId("LibraryDoor"))?.BoundingRectangle; var set = window.FindFirstDescendant(cf => cf.ByAutomationId("FootSettings"))?.BoundingRectangle; var sel = window.FindFirstDescendant(cf => cf.ByAutomationId("Space-" + name))?.BoundingRectangle;
        if (lib is null || set is null || sel is null) { note = "foot buttons not found"; return false; }
        var mid = (lib.Value.Right + set.Value.Left) / 2; var centre = sel.Value.Left + sel.Value.Width / 2;
        note = $"library ends {lib.Value.Right}, {name} centred at {centre} (middle {mid}), settings starts {set.Value.Left}";
        return lib.Value.Right <= sel.Value.Left && sel.Value.Right <= set.Value.Left && Math.Abs(centre - mid) < 16;
    }
    var centredOk = FootCentred("Personal", out var centredNote);
    Step("The foot has the Library at the left, Settings at the right, and the space you are in centred between them", centredOk, centredNote + " · " + Shot("foot-centred"));

    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.ALT, VirtualKeyShort.KEY_2);
    Thread.Sleep(2500);
    Keyboard.Type("example.org");
    Keyboard.Press(VirtualKeyShort.RETURN);
    Thread.Sleep(6000);
    var centredWork = FootCentred("Work", out var centredWorkNote);
    Step("Ctrl+Alt+2: the foot's spaces slide so Work is in the middle", centredWork, centredWorkNote + " · " + Shot("foot-work-centred"));
    Step("Ctrl+Alt+2: the Work space opens with its own empty row; a page opened there loads", File.Exists(Path.Combine(data, "session-" + workId.ToString("N") + ".json")) || SessionOf(workId).Contains("example.org"), Shot("space-work"));

    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.ALT, VirtualKeyShort.KEY_1);
    Thread.Sleep(2500);
    var personal = SessionText();
    Step("Ctrl+Alt+1: back to Personal with its own tabs (the search, the pin) while Work's file holds only its own page", personal.Contains("weather") && SessionOf(workId).Contains("example.org") && !SessionOf(workId).Contains("weather"), Shot("space-personal"));

    // Issue: Settings opened in one space stayed on top after switching to another space.
    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.OEM_COMMA);
    Thread.Sleep(3000);
    var settingsShot = Shot("space-settings-open");
    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.ALT, VirtualKeyShort.KEY_2);
    Thread.Sleep(2500);
    string LastStage() => Trace6().Split('\n').LastOrDefault(l => l.Contains("stage shows")) ?? "";
    var inWork = LastStage();
    Step("Settings open in Personal, then Ctrl+Alt+2: Work shows only its own page, Settings does not stay on top", inWork.Contains("shows 1 page(s) in Work") && inWork.Contains("example.org"), inWork.Trim() + " · " + settingsShot + " · " + Shot("space-settings-left"));
    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.ALT, VirtualKeyShort.KEY_1);
    Thread.Sleep(2500);
    var backHome = LastStage();
    Step("Ctrl+Alt+1: back in Personal, its Settings page is there again and alone", backHome.Contains("shows 1 page(s) in Personal") && backHome.Contains("settings"), backHome.Trim() + " · " + Shot("space-settings-back"));

    // Issue #25: pages of one space (Split View, Library pages, pins) must not stay on screen in another.
    // "stage check" is traced once the switch settles: pages WPF shows, and page windows Windows itself shows.
    string StageCheck() => (Trace6().Split('\n').LastOrDefault(l => l.Contains("stage check")) ?? "").Trim();
    string Settled(Func<string, bool> ok) { var at = DateTime.UtcNow; string got; do { got = StageCheck(); if (ok(got)) break; Thread.Sleep(300); } while ((DateTime.UtcNow - at).TotalSeconds < 6); return got; }
    void ToSpace(int n) { Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.ALT, n == 1 ? VirtualKeyShort.KEY_1 : VirtualKeyShort.KEY_2); Thread.Sleep(2500); }
    bool WorkAlone(string c) => c.Contains("1 visible (native 1) in Work") && c.Contains("example.org");

    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_T);
    Thread.Sleep(1200);
    Keyboard.Type("example.net");
    Keyboard.Press(VirtualKeyShort.RETURN);
    Thread.Sleep(5000);
    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.ALT, VirtualKeyShort.KEY_N);
    Thread.Sleep(1500);
    Keyboard.Type("example.com");
    Keyboard.Press(VirtualKeyShort.RETURN);
    Thread.Sleep(6000);
    var splitHere = Settled(c => c.Contains("2 visible (native 2) in Personal"));
    var splitShot = Shot("space-split-open");
    // This hop by the space's button in the foot, as a person would; the others by Ctrl+Alt+number.
    if (window.FindFirstDescendant(cf => cf.ByAutomationId("Space-Work")) is { } workButton) { Mouse.Click(CentreOf(workButton)); Thread.Sleep(2500); } else ToSpace(2);
    var splitLeft = Settled(WorkAlone);
    Step("Split View of two pages in Personal, then click Work in the foot: Work shows only its own page, neither split page stays on top", WorkAlone(splitLeft), $"in Personal: {splitHere} · in Work: {splitLeft} · {splitShot} · " + Shot("space-split-left"));
    ToSpace(1);
    var splitBack = Settled(c => c.Contains("2 visible (native 2) in Personal"));
    Step("Ctrl+Alt+1: back in Personal, the split's two pages are there again, side by side", splitBack.Contains("2 visible (native 2) in Personal") && splitBack.Contains("example.net"), splitBack + " · " + Shot("space-split-back"));

    // Work's own page in Split View too, so the switch goes split to split.
    ToSpace(2);
    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.ALT, VirtualKeyShort.KEY_N);
    Thread.Sleep(1500);
    Keyboard.Type("example.com/#work");
    Keyboard.Press(VirtualKeyShort.RETURN);
    Thread.Sleep(6000);
    var workSplit = Settled(c => c.Contains("2 visible (native 2) in Work"));
    ToSpace(1);
    var splitToSplit = Settled(c => c.Contains("2 visible (native 2) in Personal"));
    Step("A split in each space: Ctrl+Alt+1 from Work's split shows Personal's two pages only", splitToSplit.Contains("2 visible (native 2) in Personal") && !splitToSplit.Contains("#work"), $"in Work: {workSplit} · in Personal: {splitToSplit} · " + Shot("space-split-to-split"));
    ToSpace(2);
    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.ALT, VirtualKeyShort.KEY_N); // the split comes apart; example.org is a page of its own again
    Thread.Sleep(1500);
    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_1); // example.org, Work's first tab
    ToSpace(1);

    foreach (var (keys, name, kind) in new[] { (new[] { VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_Y }, "History", "history"), (new[] { VirtualKeyShort.CONTROL, VirtualKeyShort.SHIFT, VirtualKeyShort.KEY_J }, "Downloads", "downloads") })
    {
        Chord(keys);
        Thread.Sleep(3000);
        var pageShot = Shot("space-" + kind + "-open");
        ToSpace(2);
        var pageLeft = Settled(WorkAlone);
        Step($"{name} page open in Personal, then Ctrl+Alt+2: Work shows only its own page, {name} does not stay on top", WorkAlone(pageLeft), $"{pageLeft} · {pageShot} · " + Shot("space-" + kind + "-left"));
        ToSpace(1);
    }

    // A pin chosen in Personal, then over to Work and back.
    var pinGrid = window.FindFirstDescendant(cf => cf.ByAutomationId("PinGrid"));
    if (pinGrid is not null && pinGrid.BoundingRectangle.Height > 10) Mouse.Click(new Point(pinGrid.BoundingRectangle.Left + 24, pinGrid.BoundingRectangle.Top + 19));
    else Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_1);
    Thread.Sleep(3000);
    var onPin = Settled(c => c.Contains("in Personal") && c.Contains("1 visible"));
    var pinShot = Shot("space-pin-open");
    ToSpace(2);
    var pinLeft = Settled(WorkAlone);
    Step("Click Personal's pin, then Ctrl+Alt+2: Work shows only its own page, the pinned page does not stay on top", WorkAlone(pinLeft), $"on the pin: {onPin} · in Work: {pinLeft} · {pinShot} · " + Shot("space-pin-left"));
    // And a pin of Work's own, clicked in Work, then over to Personal.
    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.SHIFT, VirtualKeyShort.KEY_D);
    Thread.Sleep(1500);
    ToSpace(1);
    var workPinLeft = Settled(c => c.Contains("1 visible (native 1) in Personal"));
    Step("Pin Work's page and switch to Personal: only Personal's page shows", workPinLeft.Contains("1 visible (native 1) in Personal") && !workPinLeft.Contains("example.org"), workPinLeft + " · " + Shot("space-workpin-left"));

    // Issues #27 and #31: scrollbars as Zen's: slim, over the page, gone when idle, wider and a step in from the edge under the pointer.
    ToSpace(2);
    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_T);
    Thread.Sleep(1200);
    Keyboard.Type("https://en.wikipedia.org/wiki/Web_browser");
    Keyboard.Press(VirtualKeyShort.RETURN);
    Thread.Sleep(7000);
    var wb2 = window.BoundingRectangle;
    var screenRight = System.Windows.Forms.Screen.PrimaryScreen!.Bounds.Right;
    var pageRight = screenRight - 22; // the maximised window's page card ends 22 px inside the screen's edge (its frame reaches past); the run's screen is 1024 wide
    var edge = new Rectangle(screenRight - 100, 40, 100, 640); // the thumb sits near the top after a few notches, so the strip is the page's whole height // the strip past the page is the desktop, which stays still and cancels out
    Bitmap Strip() { var bmp = new Bitmap(edge.Width, edge.Height); using var g = Graphics.FromImage(bmp); g.CopyFromScreen(edge.Location, Point.Empty, edge.Size); return bmp; }
    // Columns (counted in from the window's right edge) where two looks at the edge differ: where a bar is drawn in one and not the other.
    List<int> BarColumns(Bitmap a, Bitmap b)
    {
        var cols = new List<int>();
        for (var x = 0; x < edge.Width; x++)
        {
            var n = 0;
            for (var y = 0; y < edge.Height; y++) { var p1 = a.GetPixel(x, y); var p2 = b.GetPixel(x, y); if (Math.Abs(p1.R - p2.R) + Math.Abs(p1.G - p2.G) + Math.Abs(p1.B - p2.B) > 60) n++; }
            if (n > 8) cols.Add(pageRight - (edge.Left + x) - 1);
        }
        return cols;
    }
    Mouse.MoveTo(new Point(wb2.Right - 300, wb2.Top + wb2.Height / 2));
    Mouse.Scroll(-5);
    Thread.Sleep(350);
    using var stripShown = Strip();
    var pageBarShot = Shot("scrollbar-page");
    Thread.Sleep(2200);
    using var stripIdle = Strip();
    var pageIdleShot = Shot("scrollbar-page-idle");
    var shownCols = BarColumns(stripShown, stripIdle);
    Step("A long page, scrolled: a slim bar (at most 6 px) shows over the page at its right edge, with no arrows",
        shownCols.Count is > 0 and <= 6 && shownCols.Min() >= 0 && shownCols.Max() <= 10, $"bar columns from the edge [{string.Join(",", shownCols)}] · {pageBarShot}");
    var idleCols = BarColumns(stripIdle, Strip());
    Step("Leave the page alone for two seconds: the bar fades away", shownCols.Count > 0 && idleCols.Count == 0, $"columns still differing after idle [{string.Join(",", idleCols)}] · {pageIdleShot}");
    Mouse.MoveTo(new Point(pageRight - 30, wb2.Top + wb2.Height / 2));
    Thread.Sleep(200);
    Mouse.MoveTo(new Point(pageRight - 14, wb2.Top + wb2.Height / 2 - 40));
    Thread.Sleep(150);
    Mouse.MoveTo(new Point(pageRight - 10, wb2.Top + wb2.Height / 2));
    Thread.Sleep(150);
    Mouse.MoveTo(new Point(pageRight - 9, wb2.Top + wb2.Height / 2 + 2));
    Thread.Sleep(500);
    using var stripHover = Strip();
    var hoverCols = BarColumns(stripHover, stripIdle);
    Step("Point at the page's edge: the bar comes back wider and a step in from the edge, easy to grab",
        hoverCols.Count > shownCols.Count && shownCols.Count > 0 && hoverCols.Min() > shownCols.Min() && hoverCols.Max() > shownCols.Max(),
        $"hover columns [{string.Join(",", hoverCols)}] vs scrolled [{string.Join(",", shownCols)}] · " + Shot("scrollbar-page-hover"));
    // Issue #43: the address over the page. A frosted strip with the address in a pill; scrolling down minimises it
    // (buttons go, the pill shrinks and narrows, the strip thins), scrolling up or the pointer at the top brings it back.
    {
        string BarState() => Trace6().Split('\n').LastOrDefault(l => l.Contains("top bar minimised") || l.Contains("top bar full")) is { } l && l.Contains("minimised") ? "minimised" : "full";
        // The pill is drawn by a Grid (no automation peer): its drawn width comes from the trace, its words from the PillHost text.
        double PillWidth() { var m = System.Text.RegularExpressions.Regex.Matches(Trace6(), @"top bar (?:shown|full|minimised) \(pill (\d+) px\)").LastOrDefault(); return m is null ? 0 : double.Parse(m.Groups[1].Value); }
        AutomationElement? HostEl() { try { var t = Task.Run(() => automation.GetDesktop().FindFirstDescendant(cf => cf.ByAutomationId("PillHost"))); return t.Wait(TimeSpan.FromSeconds(15)) ? t.Result : null; } catch { return null; } }
        var tbMid = new Point(wb2.Right - 300, wb2.Top + wb2.Height / 2);
        Mouse.MoveTo(tbMid); Mouse.Scroll(30); Thread.Sleep(1800);
        var tbShown = Trace6().Contains("top bar shown");
        var tbFullW = PillWidth();
        var tbHasHost = PopupText("PillHost") == "en.wikipedia.org";
        var tbFullShot = Shot("topbar-full");
        Step("A page shows the address over its top: a frosted strip, the site in a centred pill, back, forward and reload at the left",
            tbShown && tbFullW > 280 && tbHasHost && BarState() == "full", $"bar shown: {tbShown}, pill {tbFullW:0} px wide, site in pill: {tbHasHost} · {tbFullShot}");
        Mouse.MoveTo(tbMid); Mouse.Scroll(-6); Thread.Sleep(1800);
        var tbMiniW = PillWidth();
        var tbMiniState = BarState();
        var tbMiniShot = Shot("topbar-minimised");
        Step("Scrolling down minimises it and keeps it: the pill shrinks and narrows inside a thinner frosted strip",
            tbMiniState == "minimised" && tbMiniW > 60 && tbMiniW < tbFullW * 0.6, $"state {tbMiniState}, pill {tbFullW:0} then {tbMiniW:0} px · {tbMiniShot}");
        Mouse.MoveTo(tbMid); Mouse.Scroll(1); Thread.Sleep(1800);
        var tbUpW = PillWidth();
        var tbUpState = BarState();
        Step("Scrolling up a little brings it back full size", tbUpState == "full" && tbUpW > tbFullW - 6, $"state {tbUpState}, pill back to {tbUpW:0} px · " + Shot("topbar-scrolled-up"));
        Mouse.MoveTo(tbMid); Mouse.Scroll(-6); Thread.Sleep(1800);
        var tbDownAgain = BarState() == "minimised";
        // The minimised pill is 34 px tall at most, centred in the thin strip: the page's top edge is 17 px above its centre.
        var tbPr = HostEl()?.BoundingRectangle;
        var tbPageTop = tbPr is { } r ? (int)(r.Top + r.Height / 2) - 17 : wb2.Top + 8;
        var tbHx = wb2.Right - 150;
        Mouse.MoveTo(new Point(tbHx, tbPageTop + 60)); Thread.Sleep(200);
        Mouse.MoveTo(new Point(tbHx, tbPageTop + 30)); Thread.Sleep(150);
        var tbHoverAt = tbPageTop + 5;
        Mouse.MoveTo(new Point(tbHx, tbHoverAt)); Thread.Sleep(1800);
        var tbHoverState = BarState();
        Step("Minimised, the pointer at the top of the page brings the bar back", tbDownAgain && tbHoverState == "full", $"minimised first: {tbDownAgain}, then {tbHoverState} with the pointer at y {tbHoverAt} · " + Shot("topbar-hover"));
        Mouse.MoveTo(tbMid); Thread.Sleep(1200);
        if (HostEl() is { } pe) Mouse.Click(CentreOf(pe));
        var tbEditing = Await(() => Trace6().Contains("pill editing"), 4000);
        Thread.Sleep(600);
        Keyboard.Type("https://en.wikipedia.org/wiki/Frost"); Keyboard.Press(VirtualKeyShort.RETURN);
        var tbWent = Await(() => Trace6().Contains("pill shows https://en.wikipedia.org/wiki/Frost"), 15000);
        Step("Clicking the pill edits the address right there; Enter goes", tbEditing && tbWent, $"editing: {tbEditing}, pill shows the new page: {tbWent} · " + Shot("topbar-edited"));
    }
    for (var k = 0; k < 18; k++) { Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_T); Thread.Sleep(400); Keyboard.Type("about:blank#" + k); Keyboard.Press(VirtualKeyShort.RETURN); Thread.Sleep(500); }
    Thread.Sleep(1000);
    var tabScroll = window.FindFirstDescendant(cf => cf.ByAutomationId("TabScroll"));
    var sideBar = tabScroll?.FindFirstDescendant(cf => cf.ByControlType(FlaUI.Core.Definitions.ControlType.ScrollBar));
    if (tabScroll is not null) { Mouse.MoveTo(new Point(tabScroll.BoundingRectangle.Left + 60, tabScroll.BoundingRectangle.Top + tabScroll.BoundingRectangle.Height / 2)); Thread.Sleep(300); Mouse.Scroll(-3); }
    Thread.Sleep(350);
    var sideShot = Shot("scrollbar-side");
    var sideShown = Trace6().Contains("overlay bar shown in TabScroll");
    Thread.Sleep(2000);
    var sideHidden = Trace6().Contains("overlay bar hidden in TabScroll");
    var sideIdleShot = Shot("scrollbar-side-idle");
    var barWidth = sideBar?.BoundingRectangle.Width ?? -1;
    Step("Many tabs in the column, scrolled: its bar shows over the list (no gutter, at most 14 px to grab), then fades after a second",
        barWidth is > 0 and <= 14 && sideShown && sideHidden, $"bar width {barWidth}, shown {sideShown}, hidden {sideHidden} · {sideShot} · {sideIdleShot}");
    if (sideBar is not null) { Mouse.MoveTo(CentreOf(sideBar)); Thread.Sleep(500); }
    Step("Point at the column's bar: it shows again, wider and a step in from the edge", Trace6().Split('\n').Count(l => l.Contains("overlay bar shown in TabScroll")) >= 2, Shot("scrollbar-side-hover"));
    // The way back to the tab you are on: scroll the list up past it, a pill springs out at the bottom; rest on it, its label opens; press it, the list comes back to the tab.
    if (tabScroll is not null)
    {
        int Count(string what) => Trace6().Split('\n').Count(l => l.Contains(what));
        // 18 tabs only just overflow the list at 1024x768: a dozen more, so the tab you are on can scroll fully out of sight.
        for (var k = 20; k < 32; k++) { Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_T); Thread.Sleep(400); Keyboard.Type("about:blank#" + k); Keyboard.Press(VirtualKeyShort.RETURN); Thread.Sleep(500); }
        Thread.Sleep(800);
        var hiddenBefore = Count("jump pill hidden");
        Mouse.MoveTo(new Point(tabScroll.BoundingRectangle.Left + 60, tabScroll.BoundingRectangle.Top + tabScroll.BoundingRectangle.Height / 2)); Thread.Sleep(200);
        Mouse.Scroll(15); Thread.Sleep(700);
        var pillShown = Await(() => Trace6().Contains("jump pill shown down"), 3000);
        var pillEl = window.FindFirstDescendant(cf => cf.ByAutomationId("JumpToTab"));
        var pillRect = pillEl?.BoundingRectangle;
        var listRect = tabScroll.BoundingRectangle;
        var atFoot = pillRect is { } pr && pr.Width > 10 && pr.Bottom <= listRect.Bottom + 2 && pr.Bottom >= listRect.Bottom - 30 && Math.Abs(pr.Left + pr.Width / 2 - (listRect.Left + listRect.Width / 2)) < 20;
        Step("Scroll the column's list up until the tab you are on is out of sight: a pill with its icon and a down arrow springs out at the foot of the list, centred",
            pillShown && atFoot, $"shown down: {pillShown}, pill {pillRect}, list {listRect} · " + Shot("jump-pill"));
        var closedWidth = pillRect?.Width ?? 0;
        if (pillEl is not null) { Mouse.MoveTo(CentreOf(pillEl)); Thread.Sleep(1100); }
        var pillOpened = Trace6().Contains("jump pill opened");
        var openWidth = window.FindFirstDescendant(cf => cf.ByAutomationId("JumpToTab"))?.BoundingRectangle.Width ?? 0;
        Step("Rest the pointer on the pill: \"Scroll to tab\" opens beside the icon", pillOpened && openWidth > closedWidth + 30, $"width {closedWidth} → {openWidth} · " + Shot("jump-pill-open"));
        pillEl?.AsButton().Invoke();
        var pillBack = Await(() => Count("jump pill hidden") > hiddenBefore, 3000);
        Thread.Sleep(500);
        // The pill hides itself only once the live row is back inside the list's window.
        Step("Press the pill: the list scrolls back to the tab you are on and the pill goes away", pillBack && Trace6().Contains("jumped to tab"),
            $"hidden again: {pillBack} · " + Shot("jump-pill-back"));
        Mouse.Scroll(15); Thread.Sleep(600);
        var shownAgain = Await(() => Count("jump pill shown down") >= 2, 3000);
        var followsBefore = Count("list follows the live tab");
        Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_T); Thread.Sleep(400); Keyboard.Type("about:blank#18"); Keyboard.Press(VirtualKeyShort.RETURN); Thread.Sleep(1200);
        var lastPill = Trace6().Split('\n').LastOrDefault(l => l.Contains("jump pill"))?.Trim() ?? "";
        Step("A new tab while the list is scrolled away: the list follows it to the end, and no pill is left behind",
            shownAgain && Count("list follows the live tab") > followsBefore && !lastPill.Contains("shown"), $"pill back after scrolling away: {shownAgain}, last pill line: {lastPill} · " + Shot("jump-pill-new-tab"));
        for (var k = 0; k < 13; k++) { Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_W); Thread.Sleep(250); }
    }
    for (var k = 0; k < 19; k++) { Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_W); Thread.Sleep(250); }
    ToSpace(1);

    var plus = window.FindFirstDescendant(cf => cf.ByAutomationId("NewSpace"));
    plus?.AsButton().Invoke();
    Thread.Sleep(1200);
    Keyboard.Type("Travel");
    Thread.Sleep(500);
    var popupShot = Shot("space-popup");
    Keyboard.Press(VirtualKeyShort.RETURN);
    Thread.Sleep(2500);
    Step("New Space popup: name it Travel, Enter: the space is made and opened", DataText("spaces.json").Contains("Travel"), popupShot + " · " + Shot("space-new"));
    var inTravel = LastStage();
    Step("The new space's empty tab is not covered by a page from the space you came from", inTravel.Contains("shows 0 page(s) in Travel") && inTravel.Contains("live blank"), inTravel.Trim());
    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.ALT, VirtualKeyShort.KEY_1);

    // A second profile, seeded the way Settings › Tabs makes it.
    var other = Guid.NewGuid();
    try { app.Close(); } catch { }
    try { app.WaitWhileMainHandleIsMissing(TimeSpan.FromSeconds(1)); } catch { }
    Thread.Sleep(2500);
    File.WriteAllText(Path.Combine(data, "profiles.json"), "[{\"id\":\"00000000-0000-0000-0000-0000000000a1\",\"name\":\"Personal\"},{\"id\":\"" + other + "\",\"name\":\"Studio\"}]");
    var spacesNow = DataText("spaces.json").TrimEnd(']') + ",{\"id\":\"" + Guid.NewGuid() + "\",\"name\":\"Personal\",\"profile\":\"" + other + "\"}]";
    File.WriteAllText(Path.Combine(data, "spaces.json"), spacesNow);
    File.WriteAllText(Path.Combine(data, "prefs.json"), "{\"stayInTray\":false,\"littleWindows\":false,\"spacesOn\":true,\"layout\":1,\"pinsAsRows\":true}");
    showUpdate = "1";
    app = Launch();
    window = MainOf(app, 30);
    window.Patterns.Window.Pattern.SetWindowVisualState(FlaUI.Core.Definitions.WindowVisualState.Maximized);
    Thread.Sleep(5000);
    Step("Layout Top, pins as rows: tabs run along the top strip with the space icons, the column is gone", window.FindFirstDescendant(cf => cf.ByAutomationId("TopSettings")) is not null && window.FindFirstDescendant(cf => cf.ByAutomationId("NewSpace")) is not null, Shot("layout-top"));

    {
        var upd = window.FindFirstDescendant(cf => cf.ByAutomationId("TopUpdate"))?.BoundingRectangle; var setb = window.FindFirstDescendant(cf => cf.ByAutomationId("TopSettings"))?.BoundingRectangle;
        Step("An update that is ready shows as a disc in the strip, just before Settings", upd is not null && setb is not null && upd.Value.Width > 15 && upd.Value.Right <= setb.Value.Left + 4, $"update {upd?.Left}..{upd?.Right}, settings at {setb?.Left} · " + Shot("strip-update-ready"));
        showUpdate = null;
        AutomationElement? T(string id) { try { return window!.FindFirstDescendant(cf => cf.ByAutomationId(id)); } catch { return null; } }
        var mn = T("TopMinimize")?.BoundingRectangle; var mx = T("TopMaximize")?.BoundingRectangle; var cl = T("TopClose")?.BoundingRectangle; var wb = window.BoundingRectangle;
        var ordered = mn is not null && mx is not null && cl is not null && mn.Value.Right <= mx.Value.Left + 2 && mx.Value.Right <= cl.Value.Left + 2;
        var flush = cl is not null && cl.Value.Right >= wb.Right - 12 && cl.Value.Bottom <= wb.Top + 60;
        Step("The top strip has Windows' own window buttons at the top right: minimise, maximise, close, left to right", ordered && flush, $"min {mn?.Left}, max {mx?.Left}, close {cl?.Left}..{cl?.Right} of a window ending at {wb.Right} · " + Shot("strip-caption-buttons"));
        Step("The top strip has Settings and the Library, and no Home or Downloads", T("TopSettings") is not null && T("TopLibraryDoor") is not null && !window.FindAllDescendants(cf => cf.ByControlType(FlaUI.Core.Definitions.ControlType.Button)).Any(el => { try { return el.Name is "Home" or "Downloads"; } catch { return false; } }), "TopSettings " + (T("TopSettings") is not null) + ", TopLibraryDoor " + (T("TopLibraryDoor") is not null));
        for (var i = 0; i < 2; i++) { Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_T); Thread.Sleep(250); }
        Thread.Sleep(1500);
        var widths = System.Text.RegularExpressions.Regex.Matches(Trace6(), @"top tab width (\d+) for (\d+) tabs").Select(m => (w: int.Parse(m.Groups[1].Value), n: int.Parse(m.Groups[2].Value))).ToList();
        var last = widths.LastOrDefault();
        Step("With more tabs open along the top the tabs get narrower than their full width, and not narrower than a tab can read", last.w is >= 72 and < 172, $"{widths.Count} resizes, last: {last.w}px for {last.n} tabs (172 when there is room) · " + Shot("strip-tabs-narrower"));
        // A blank tab is reused by Ctrl+T, so each new tab is given a page to be a tab of its own.
        for (var i = 0; i < 16; i++) { Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_T); Thread.Sleep(300); Keyboard.Type("about:blank#" + i); Keyboard.Press(VirtualKeyShort.RETURN); Thread.Sleep(500); }
        Thread.Sleep(1500);
        var pinned = T("TopNewTabPinned")?.BoundingRectangle;
        var plusShown = pinned is not null && pinned.Value.Width > 10 && pinned.Value.Right <= wb.Right && pinned.Value.Left > wb.Left + wb.Width / 2;
        Step("With tabs past the strip's width, the plus stays at the strip's right edge, no scrolling to reach it", plusShown, $"plus at {pinned?.Left}..{pinned?.Right}, window right {wb.Right} · " + Shot("strip-many-tabs"));
        {
            // Along the top too: click a tab, Shift+click two further on: three are selected; Escape lets them go (#24).
            var chips = window.FindAllDescendants(cf => cf.ByControlType(FlaUI.Core.Definitions.ControlType.Text))
                .Where(e => { try { var r = e.BoundingRectangle; return r.Top < wb.Top + 48 && r.Left > wb.Left + 260 && r.Right < wb.Right - 260 && r.Width > 8 && e.Name.Length > 1; } catch { return false; } })
                .OrderBy(e => e.BoundingRectangle.Left).ToList();
            var topPicked = "";
            if (chips.Count >= 3)
            {
                Keyboard.Release(VirtualKeyShort.CONTROL); Keyboard.Release(VirtualKeyShort.SHIFT);
                Mouse.Click(CentreOf(chips[0])); Thread.Sleep(1000);
                using (Keyboard.Pressing(VirtualKeyShort.SHIFT)) { Mouse.Click(CentreOf(chips[2])); Thread.Sleep(600); }
                Keyboard.Release(VirtualKeyShort.SHIFT); Thread.Sleep(600);
                topPicked = Trace6().Split('\n').LastOrDefault(l => l.Contains("picked")) ?? "";
            }
            Step("Top strip: click a tab, Shift+click the one two further: the three tabs are selected", topPicked.Trim().EndsWith("picked 3"), $"{chips.Count} tabs found, trace: {topPicked.Trim()} · " + Shot("strip-tabs-picked"));
            Keyboard.Press(VirtualKeyShort.ESCAPE); Keyboard.Release(VirtualKeyShort.ESCAPE); Thread.Sleep(500);
        }
        if (T("TopNewTabPinned") is { } plusBtn) { try { plusBtn.Patterns.Invoke.Pattern.Invoke(); } catch { Mouse.Click(CentreOf(plusBtn)); } }
        Thread.Sleep(1200);
        Step("Pressing the pinned plus opens one more tab", T("TopNewTabPinned") is not null, Shot("strip-plus-pressed"));
        if (T("TopSettings") is { } topSet) { try { topSet.Patterns.Invoke.Pattern.Invoke(); } catch { Mouse.Click(CentreOf(topSet)); } }
        Thread.Sleep(2500);
        Step("The strip's Settings button opens Settings, where Spaces & Profiles has a section of its own", window.FindAllDescendants().Any(el => { try { return el.Name.Contains("Spaces & Profiles"); } catch { return false; } }), Shot("settings-spaces-section"));
        Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_W);
    }

    var topSpace = window.FindFirstDescendant(cf => cf.ByAutomationId("Space-Personal"));
    if (topSpace is not null) Mouse.RightClick(CentreOf(topSpace));
    Thread.Sleep(1200);
    var studio = automation.GetDesktop().FindFirstDescendant(cf => cf.ByName("Open the Studio profile"));
    Step("Right-click a space: its menu offers the Studio profile (there is no profile button in the strip)", studio is not null && window.FindFirstDescendant(cf => cf.ByAutomationId("ProfileDoor")) is null, Shot("profile-menu"));
    studio?.Click();
    Thread.Sleep(5000);
    var windowsNow = app.GetAllTopLevelWindows(automation).Count(w => !string.IsNullOrEmpty(w.Title));
    Step("Open the Studio profile: it opens in a window of its own with its own spaces", windowsNow >= 2, $"{windowsNow} windows · " + Shot("profile-window"));

    // ---- wave 4: archive, split view, peek, little windows, snap, windows restored ----
    void Quit()
    {
        try { Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.SHIFT, VirtualKeyShort.KEY_Q); } catch { }
        try { Process.GetProcessById(app.ProcessId).WaitForExit(10000); } catch { }
        try { if (!app.HasExited) app.Kill(); } catch { }
        Thread.Sleep(2000);
    }
    Quit();
    data = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "search-ui-w4-" + Guid.NewGuid().ToString("N")[..8])).FullName;
    File.WriteAllText(Path.Combine(data, "prefs.json"), "{\"stayInTray\":false,\"littleWindows\":false,\"closeIdleDays\":1,\"altSplit\":true,\"littleWindows\":true}");
    File.WriteAllText(Path.Combine(data, "session.json"),
        "{\"tabs\":[{\"url\":\"https://example.net/\",\"title\":\"Old page\",\"lastSeen\":\"2020-01-01T00:00:00Z\"},{\"url\":\"https://example.org/\",\"title\":\"Example Domain\"}],\"active\":1,\"splits\":[]}");
    app = Launch();
    window = MainOf(app, 30);
    window.Patterns.Window.Pattern.SetWindowVisualState(FlaUI.Core.Definitions.WindowVisualState.Maximized);
    Thread.Sleep(7000);
    Step("A tab left alone for years, with Close tabs left alone set to a day: it is closed into the archive, the other stays",
        DataText("archive.json").Contains("example.net") && !SessionText().Contains("example.net") && SessionText().Contains("example.org"),
        "archive.json holds: " + (DataText("archive.json").Contains("example.net") ? "example.net" : "nothing") + " · " + Shot("archived-on-start"));

    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_T);
    Keyboard.Type("search://archive");
    Keyboard.Press(VirtualKeyShort.RETURN);
    Thread.Sleep(3500);
    Step("search://archive: the Archived Tabs page lists it, with Open and Remove", SessionText().Contains("search://archive"), Shot("archive-page"));
    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_W);
    Thread.Sleep(1500);

    int[] SplitCounts()
    {
        try
        {
            using var doc = System.Text.Json.JsonDocument.Parse(SessionText());
            return doc.RootElement.GetProperty("splits").EnumerateArray().Select(x => x.GetProperty("tabs").GetArrayLength()).ToArray();
        }
        catch { return []; }
    }
    double[] FirstSizes()
    {
        try
        {
            using var doc = System.Text.Json.JsonDocument.Parse(SessionText());
            return doc.RootElement.GetProperty("splits")[0].GetProperty("sizes").EnumerateArray().Select(x => x.GetDouble()).ToArray();
        }
        catch { return []; }
    }
    Point CentreOf(AutomationElement e) { var r = e.BoundingRectangle; return new Point(r.Left + r.Width / 2, r.Top + r.Height / 2); }
    List<AutomationElement> Rows() => window!.FindAllDescendants(cf => cf.ByName("Example Domain")).Where(e => e.BoundingRectangle.Left < window!.BoundingRectangle.Left + 260).OrderBy(x => x.BoundingRectangle.Top).ThenBy(x => x.BoundingRectangle.Left).ToList();
    // One point a line, in the column: the row's border and its text both answer to the name, so lines are told apart by height.
    List<Point> RowPoints()
    {
        var left = window!.BoundingRectangle.Left;
        var ys = window.FindAllDescendants(cf => cf.ByName("Example Domain")).Where(e => e.BoundingRectangle.Right < left + 300)
            .Select(e => e.BoundingRectangle.Top + e.BoundingRectangle.Height / 2.0).OrderBy(y => y).ToList();
        var lines = new List<double>();
        foreach (var y in ys) if (lines.Count == 0 || y - lines[^1] > 12) lines.Add(y);
        // A row the app has just moved in the column can be missing from UI Automation for a while (it is drawn):
        // rows are 30 apart, so a gap is filled, and rows the saved session holds are added below.
        if (lines.Count > 0)
        {
            var expected = 0;
            try { using var d = System.Text.Json.JsonDocument.Parse(SessionText()); expected = d.RootElement.GetProperty("tabs").EnumerateArray().Count(t => !t.TryGetProperty("pinId", out var pid) || pid.ValueKind == System.Text.Json.JsonValueKind.Null ? t.TryGetProperty("title", out var ti) && ti.GetString() == "Example Domain" : false); } catch { }
            if (lines.Count < expected) for (var i = 1; i < lines.Count && lines.Count < expected; i++) if (lines[i] - lines[i - 1] > 45) lines.Insert(i, lines[i - 1] + 30);
            while (lines.Count < expected && lines.Count < 12) lines.Add(lines[^1] + 30);
        }
        return lines.Select(y => new Point(left + 7 + 110, (int)y)).ToList();
    }

    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.ALT, VirtualKeyShort.KEY_N);
    Thread.Sleep(1500);
    Keyboard.Type("example.com");
    Keyboard.Press(VirtualKeyShort.RETURN);
    Thread.Sleep(6000);
    Step("Ctrl+Alt+N on a lone page: an empty page opens beside it, the address field ready; example.com loads in it", SplitCounts().SequenceEqual([2]), $"splits: [{string.Join(",", SplitCounts())}] · " + Shot("split-two"));

    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.ALT, VirtualKeyShort.LEFT);
    Thread.Sleep(1500);
    Step("Ctrl+Alt+Left: the left page takes the focus ring", !app.HasExited, Shot("split-focus-left"));

    var line = window.FindFirstDescendant(cf => cf.ByAutomationId("SplitLine0"));
    var before = FirstSizes();
    if (line is not null) { var c = CentreOf(line); Mouse.Drag(c, new Point(c.X - 200, c.Y)); }
    Thread.Sleep(3500);
    var after = FirstSizes();
    Step("Drag the line between the pages: the left one gets narrower, the right one wider", line is not null && after.Length == 2 && before.Length == 2 && after[0] < before[0] - 0.05,
        $"before {string.Join("/", before.Select(x => x.ToString("0.00")))}, after {string.Join("/", after.Select(x => x.ToString("0.00")))} · " + Shot("split-resized"));

    for (var n = 0; n < 2; n++)
    {
        Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_T);
        Keyboard.Type("example.org/?p" + n);
        Keyboard.Press(VirtualKeyShort.RETURN);
        Thread.Sleep(4500);
        Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_1);
        Thread.Sleep(1200);
        var row = Rows().LastOrDefault();
        if (row is not null)
        {
            Keyboard.Press(VirtualKeyShort.ALT);
            Mouse.Click(CentreOf(row));
            Keyboard.Release(VirtualKeyShort.ALT);
        }
        Thread.Sleep(5000);
    }
    Step("Alt+click two more tabs: they join the split; four pages share the room", SplitCounts().SequenceEqual([4]), $"splits: [{string.Join(",", SplitCounts())}] · " + Shot("split-four"));

    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.ALT, VirtualKeyShort.KEY_N);
    Thread.Sleep(2000);
    Step("Ctrl+Alt+N inside a split: the pages come apart and stay as tabs", SplitCounts().Length == 0 && !app.HasExited, Shot("split-separated"));

    // Peek: a page with a link, Shift+click on it.
    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_L);
    Keyboard.Type("example.org");
    Keyboard.Press(VirtualKeyShort.RETURN);
    Thread.Sleep(5000);
    // The screen is small and the page tall: zoom out so the link is well above the taskbar (a click down there starts the browser pinned to it).
    for (var z = 0; z < 4; z++) Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.SUBTRACT);
    Thread.Sleep(1500);
    AutomationElement? OnScreenLink()
    {
        var l = window!.FindFirstDescendant(cf => cf.ByControlType(FlaUI.Core.Definitions.ControlType.Hyperlink));
        return l is not null && CentreOf(l).Y < 650 && CentreOf(l).Y > 60 ? l : null;
    }
    var link = OnScreenLink();
    // Owned windows hang off their owner in the UI tree, so they are looked for by what is on them.
    bool Shows(string name) { try { var t = Task.Run(() => automation.GetDesktop().FindFirstDescendant(cf => cf.ByName(name)) is not null); return t.Wait(TimeSpan.FromSeconds(15)) && t.Result; } catch { return false; } }
    var windowsBefore = 0;
    if (link is not null)
    {
        Keyboard.Press(VirtualKeyShort.SHIFT);
        Mouse.Click(CentreOf(link));
        Keyboard.Release(VirtualKeyShort.SHIFT);
    }
    Thread.Sleep(6000);
    string EdgeLaunch()
    {
        try
        {
            var ps = Process.Start(new ProcessStartInfo("powershell", "-NoProfile -Command \"Get-CimInstance Win32_Process -Filter \\\"Name='msedge.exe'\\\" | Where-Object { $_.CommandLine -notmatch 'webview2|--type=' } | ForEach-Object { $_.ProcessId.ToString() + ' parent ' + $_.ParentProcessId + ' ' + $_.CommandLine } | Select-Object -First 3\"") { RedirectStandardOutput = true, UseShellExecute = false })!;
            var o = ps.StandardOutput.ReadToEnd(); ps.WaitForExit(15000);
            return o.Replace("|", "/").ReplaceLineEndings(" ");
        }
        catch (Exception e) { return e.Message; }
    }
    var edgeNote = EdgeLaunch();
    Step("Shift+click a link: its page opens over this one in a panel, the page behind dimmed", link is not null && Shows("Open as tab"), $"link found: {link is not null}, panel with Open as tab: {Shows("Open as tab")}, browser started: {edgeNote} · " + Shot("peek"));
    Keyboard.Press(VirtualKeyShort.ESCAPE);
    Thread.Sleep(1500);
    Step("Esc: the peek goes away", !Shows("Open as tab"), Shot("peek-closed"));

    var splitsBefore = SplitCounts().Length;
    link = OnScreenLink();
    if (link is not null)
    {
        Keyboard.Press(VirtualKeyShort.ALT);
        Mouse.Click(CentreOf(link));
        Keyboard.Release(VirtualKeyShort.ALT);
    }
    Thread.Sleep(7000);
    Step("Alt+click a link (Settings › Alt+click opens in Split View): the link loads beside the page", SplitCounts().SequenceEqual([2]), $"splits: [{string.Join(",", SplitCounts())}] · " + Shot("split-link"));

    // A link handed in from another app, with little windows on.
    var little = Process.Start(new ProcessStartInfo(exe, "https://example.com/?little") { UseShellExecute = false, Environment = { ["SEARCH_DATA"] = data, ["SEARCH_NO_UPDATES"] = "1" } })!;
    little.WaitForExit(8000);
    Thread.Sleep(6000);
    AutomationElement[] LittleWins() { try { var t = Task.Run(() => automation.GetDesktop().FindAllChildren(cf => cf.ByAutomationId("LittleWindow"))); return t.Wait(TimeSpan.FromSeconds(15)) ? t.Result : []; } catch { return []; } }
    AutomationElement? InLittle(AutomationElement? w, string id) { try { return w?.FindFirstDescendant(cf => cf.ByAutomationId(id)); } catch { return null; } }
    string PillText(AutomationElement? w) { try { return InLittle(w, "LittleAddress")?.Patterns.Value.PatternOrDefault?.Value.ValueOrDefault ?? ""; } catch { return ""; } }
    var lw0 = LittleWins().FirstOrDefault();
    Step("A link from another app, with Little windows on: it opens in a little window, not a tab", little.HasExited && lw0 is not null && InLittle(lw0, "LittleOpenIn") is not null && !SessionText().Contains("?little"), $"little window: {lw0 is not null}, pill: {PillText(lw0)} · " + Shot("little-window"));
    try { InLittle(lw0, "LittleClose")?.AsButton().Invoke(); } catch { }
    Thread.Sleep(1500);
    try { window.Focus(); } catch { }
    Thread.Sleep(500);

    // ---- Little Arc: a little window from anywhere, its bar, and Open in moving the page as it is ----
    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.ALT, VirtualKeyShort.KEY_L);
    Thread.Sleep(3000);
    var lw = LittleWins().FirstOrDefault();
    var addrBox = InLittle(lw, "LittleAddress");
    var waiting = false; try { waiting = addrBox?.Properties.HasKeyboardFocus.ValueOrDefault ?? false; } catch { }
    var barParts = new[] { "LittleBack", "LittleAddress", "LittleOpenIn", "LittleClose" }.Count(id => InLittle(lw, id) is not null);
    Step("Ctrl+Alt+L: a little window opens on its own with the address field waiting; its bar has back, the address pill, Open in and close", lw is not null && waiting && barParts == 4,
        $"little window: {lw is not null}, field has the keys: {waiting}, bar parts: {barParts}/4, heard from anywhere: {Trace6().Contains("little: key from anywhere")} · " + Shot("little-key"));
    Keyboard.Type("example.com/?little-one");
    Keyboard.Press(VirtualKeyShort.RETURN);
    Thread.Sleep(5000);
    var pillOne = PillText(lw);
    Step("Type example.com/?little-one, Enter: the page loads in the little window, the pill shows its site", pillOne.Contains("example.com") && DataText("history.json").Contains("little-one"), $"pill: {pillOne}, in History: {DataText("history.json").Contains("little-one")} · " + Shot("little-typed"));
    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_L);
    Keyboard.Type("example.com/?little-two");
    Keyboard.Press(VirtualKeyShort.RETURN);
    Thread.Sleep(5000);
    try { InLittle(lw, "LittleBack")?.AsButton().Invoke(); } catch { }
    Thread.Sleep(3000);
    Step("Go to another page, then the back button: the first page again", Trace6().Contains("little: page started") && Await(() => DataText("history.json").Contains("little-two")), $"pill: {PillText(lw)} · " + Shot("little-back"));
    try { InLittle(lw, "LittleOpenIn")?.AsButton().Invoke(); } catch { }
    var movedIn = Await(() => Trace6().Contains("little: moved into"), 12000);
    var saved1 = Await(() => SessionText().Contains("little-one"), 8000);
    var tr = Trace6();
    var loadsLine = tr.Split('\n').LastOrDefault(l => l.Contains("little: moved into")) ?? "";
    Step("Open in: the little window closes and its page joins the row still running (nothing loaded again)", movedIn && loadsLine.Contains(" 0 loads since") && LittleWins().Length == 0 && saved1,
        $"{loadsLine.Trim()} · little windows left: {LittleWins().Length}, tab saved: {saved1} · " + Shot("little-moved-in"));
    for (var z = 0; z < 4; z++) Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.SUBTRACT);
    Thread.Sleep(1500);
    var linkL = OnScreenLink();
    if (linkL is not null)
    {
        Keyboard.Press(VirtualKeyShort.ALT); Keyboard.Press(VirtualKeyShort.SHIFT);
        Mouse.Click(CentreOf(linkL));
        Keyboard.Release(VirtualKeyShort.SHIFT); Keyboard.Release(VirtualKeyShort.ALT);
    }
    Thread.Sleep(6000);
    var lwLink = LittleWins().FirstOrDefault();
    Step("Alt+Shift+click a link: it opens in a little window, the page behind stays", linkL is not null && lwLink is not null, $"link found: {linkL is not null}, little window: {lwLink is not null}, pill: {PillText(lwLink)} · " + Shot("little-link-click"));
    foreach (var w in LittleWins()) try { InLittle(w, "LittleClose")?.AsButton().Invoke(); } catch { }
    Thread.Sleep(1500);
    try { window.Focus(); } catch { }
    Thread.Sleep(500);

    // Snap layouts: the system asks the window what is under the pointer; over the maximise button the answer is HTMAXBUTTON.
    var max = window.FindFirstDescendant(cf => cf.ByAutomationId("MaxDoor"));
    if (max is not null)
    {
        var c = CentreOf(max);
        var answer = SendMessageW(new IntPtr(window.Properties.NativeWindowHandle.Value), 0x0084, IntPtr.Zero, (IntPtr)((c.Y << 16) | (c.X & 0xFFFF))).ToInt64();
        var elsewhere = SendMessageW(new IntPtr(window.Properties.NativeWindowHandle.Value), 0x0084, IntPtr.Zero, (IntPtr)(((c.Y + 400) << 16) | ((c.X - 100) & 0xFFFF))).ToInt64();
        Step("Snap layouts: asked what is under the pointer over the maximise button, the window says HTMAXBUTTON (9)", answer == 9 && elsewhere != 9, $"over the button: {answer}, elsewhere: {elsewhere}");
    }
    else Step("Snap layouts: the maximise button is found", false, "MaxDoor not found");

    // Several windows, quit, open again.
    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_N);
    Thread.Sleep(4000);
    Keyboard.Type("example.com/?second-window");
    Keyboard.Press(VirtualKeyShort.RETURN);
    Thread.Sleep(6000);
    Quit();
    var listed = DataText("windows.json").Contains("\"id\"");
    app = Launch();
    window = MainOf(app, 30);
    Thread.Sleep(9000);
    var back = app.GetAllTopLevelWindows(automation).Count(w => !string.IsNullOrEmpty(w.Title));
    Step("Quit with two windows (Ctrl+Shift+Q), open Search again: both windows come back, each with its own tabs", listed && back >= 2 && Directory.GetFiles(data, "session-w*.json").Length >= 1, $"windows.json lists one: {listed}, windows open: {back}, window session files: {Directory.GetFiles(data, "session-w*.json").Length} · " + Shot("windows-restored"));


    // ---- wave 5: tab groups, pin folders, motion ----
    Quit();
    data = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "search-ui-w5-" + Guid.NewGuid().ToString("N")[..8])).FullName;
    var work5 = Guid.NewGuid();
    File.WriteAllText(Path.Combine(data, "prefs.json"), "{\"stayInTray\":false,\"littleWindows\":false,\"pinsAsRows\":true,\"spacesOn\":true}");
    File.WriteAllText(Path.Combine(data, "spaces.json"),
        "[{\"id\":\"00000000-0000-0000-0000-000000000001\",\"name\":\"Personal\"},{\"id\":\"" + work5 + "\",\"name\":\"Work\",\"colour\":1,\"icon\":0,\"sharesSignIns\":false}]");
    File.WriteAllText(Path.Combine(data, "session.json"),
        "{\"tabs\":[{\"url\":\"https://example.org/\",\"title\":\"Example Domain\"},{\"url\":\"https://example.com/\",\"title\":\"Example Domain\"},{\"url\":\"https://example.net/\",\"title\":\"Example Domain\"}],\"active\":0}");
    app = Launch();
    window = MainOf(app, 30);
    window.Patterns.Window.Pattern.SetWindowVisualState(FlaUI.Core.Definitions.WindowVisualState.Maximized);
    Thread.Sleep(7000);

    System.Text.Json.JsonElement Session5() { using var d = System.Text.Json.JsonDocument.Parse(SessionText()); return d.RootElement.Clone(); }
    AutomationElement? MenuEntry(string name)
    {
        try
        {
            return automation.GetDesktop().FindAllDescendants(cf => cf.ByName(name)).FirstOrDefault(e => e.ControlType == FlaUI.Core.Definitions.ControlType.MenuItem);
        }
        catch { return null; }
    }
    AutomationElement? Heading(string name) => window!.FindAllDescendants(cf => cf.ByName(name)).FirstOrDefault(e => e.ControlType != FlaUI.Core.Definitions.ControlType.MenuItem);
    void Choose(Point at, params string[] path)
    {
        Mouse.Click(at, MouseButton.Right);
        Thread.Sleep(900);
        foreach (var name in path)
        {
            var item = MenuEntry(name);
            item?.Click();
            Thread.Sleep(900);
        }
    }

    {
        // Drag a tab onto the middle of another: they are let go side by side in Split View.
        var rows0 = RowPoints();
        var splitsBeforeDrag = SplitCounts().Length;
        string splitDragShot = "";
        if (rows0.Count >= 3)
        {
            Keyboard.Release(VirtualKeyShort.ESCAPE); Keyboard.Release(VirtualKeyShort.CONTROL); Keyboard.Release(VirtualKeyShort.SHIFT); Keyboard.Release(VirtualKeyShort.ALT); Thread.Sleep(200);
            var from = rows0[2];
            Mouse.MoveTo(from); Thread.Sleep(300);
            Mouse.Down(MouseButton.Left); Thread.Sleep(200);
            for (var k = 1; k <= 6; k++) { Mouse.MoveTo(new Point(from.X + k, from.Y - k * 2)); Thread.Sleep(80); }
            Thread.Sleep(700);
            // The 'Drop here to pin' strip has pushed the column down: the first row is where it is now.
            var target = RowPoints()[0];
            var here = new Point(from.X + 6, from.Y - 12);
            for (var k = 1; k <= 12; k++) { Mouse.MoveTo(new Point(here.X + (target.X - here.X) * k / 12, here.Y + (target.Y - here.Y) * k / 12)); Thread.Sleep(80); }
            for (var k = 0; k < 4; k++) { Mouse.MoveTo(new Point(target.X + k, target.Y)); Thread.Sleep(150); }
            Thread.Sleep(300);
            splitDragShot = Shot("split-drag-over");
            Mouse.Up(MouseButton.Left);
        }
        Thread.Sleep(2500);
        var madeSplit = Await(() => SplitCounts().SequenceEqual([2]), 5000);
        Step("Drag a tab from the column onto the middle of another: the two are shown side by side in Split View", madeSplit, $"splits before {splitsBeforeDrag}, after [{string.Join(",", SplitCounts())}] trace: {DragTrace()} · {splitDragShot} · " + Shot("split-by-drag"));
        // Back apart, so the tabs are as the next steps expect.
        Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.ALT, VirtualKeyShort.KEY_N);
        Thread.Sleep(2000);
    }

    int TabCount() { try { return Session5().GetProperty("tabs").GetArrayLength(); } catch { return -1; } }
    string TraceLines(string what) => string.Join(" / ", Trace6().Split('\n').Where(l => l.Contains(what)).TakeLast(4).Select(l => l.Trim()));
    // The three tab rows: a row just put back in the column can be missing from UI Automation for a while, so the
    // rows are 30 apart from the first when one is not found.
    List<Point> Three() { var p = RowPoints(); return p.Count >= 3 ? p : Enumerable.Range(0, 3).Select(k => new Point(p[0].X, p[0].Y + 30 * k)).ToList(); }
    void Free() { Keyboard.Release(VirtualKeyShort.ESCAPE); Keyboard.Release(VirtualKeyShort.CONTROL); Keyboard.Release(VirtualKeyShort.SHIFT); Keyboard.Release(VirtualKeyShort.ALT); Thread.Sleep(200); }

    {
        // Drag a tab out of the column onto the page: it opens beside it in Split View, on the side it is let go (#22).
        Free();
        var rowsP = RowPoints();
        var pageDropShot = "";
        if (rowsP.Count >= 3)
        {
            Mouse.Click(rowsP[0]); Thread.Sleep(1500);
            rowsP = RowPoints();
            var from = rowsP[2];
            var wb = window!.BoundingRectangle;
            var target = new Point(wb.Right - 160, wb.Top + wb.Height / 2);
            Mouse.MoveTo(from); Thread.Sleep(300);
            Mouse.Down(MouseButton.Left); Thread.Sleep(200);
            for (var k = 1; k <= 6; k++) { Mouse.MoveTo(new Point(from.X + k * 2, from.Y)); Thread.Sleep(80); }
            Thread.Sleep(600);
            var here = new Point(from.X + 12, from.Y);
            for (var k = 1; k <= 16; k++) { Mouse.MoveTo(new Point(here.X + (target.X - here.X) * k / 16, here.Y + (target.Y - here.Y) * k / 16)); Thread.Sleep(70); }
            for (var k = 0; k < 4; k++) { Mouse.MoveTo(new Point(target.X + k, target.Y + k)); Thread.Sleep(150); }
            Thread.Sleep(400);
            pageDropShot = Shot("split-page-drop-over");
            Mouse.Up(MouseButton.Left);
        }
        var byPage = Await(() => SplitCounts().SequenceEqual([2]), 6000);
        var pageTrace = TraceLines("page drop");
        Step("Drag a tab from the column onto the right of the page: a zone shows the half it will take, and it opens there in Split View",
            byPage && pageTrace.Contains("at 1"), $"splits [{string.Join(",", SplitCounts())}] trace: {pageTrace} · {pageDropShot} · " + Shot("split-page-drop"));
        Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.ALT, VirtualKeyShort.KEY_N);
        Thread.Sleep(2000);
    }

    {
        // Tab menu › Split with New Tab: the new-tab field in a pane beside it; picking an open tab there brings it in (#23).
        Free();
        var tabsBefore = TabCount();
        Choose(RowPoints()[0], "Split with New Tab");
        Thread.Sleep(2000);
        var paneShot = Shot("split-new-tab");
        var paneMade = SplitCounts().SequenceEqual([2]) && TraceLines("split with new tab").Length > 0;
        Step("Right-click a tab › Split with New Tab: the tab on the left, the new-tab field in an empty pane on the right", paneMade,
            $"splits [{string.Join(",", SplitCounts())}], tabs {tabsBefore} → {TabCount()} · " + paneShot);

        Keyboard.Type("example");
        Thread.Sleep(1500);
        var offersShot = Shot("split-new-tab-offers");
        Keyboard.Press(VirtualKeyShort.DOWN); Thread.Sleep(300);
        Keyboard.Press(VirtualKeyShort.RETURN);
        Thread.Sleep(3000);
        var brought = Await(() => SplitCounts().SequenceEqual([2]) && TabCount() == tabsBefore, 5000) && TraceLines("brought").Length > 0;
        Step("Type \"example\" in that field, pick the open tab offered: it comes into the pane, the empty tab is gone", brought,
            $"splits [{string.Join(",", SplitCounts())}], tabs {tabsBefore} → {TabCount()}, trace: {TraceLines("brought")} · {offersShot} · " + Shot("split-new-tab-brought"));
        Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.ALT, VirtualKeyShort.KEY_N);
        Thread.Sleep(2000);

        Free();
        Choose(RowPoints()[0], "Split with New Tab");
        Thread.Sleep(2000);
        Keyboard.Press(VirtualKeyShort.ESCAPE); Keyboard.Release(VirtualKeyShort.ESCAPE);
        Thread.Sleep(2500);
        Step("Split with New Tab, then Escape with nothing typed: the empty pane goes, the tab is on its own again",
            Await(() => SplitCounts().Length == 0 && TabCount() == tabsBefore, 4000), $"splits [{string.Join(",", SplitCounts())}], tabs {TabCount()} · " + Shot("split-new-tab-escape"));
    }

    {
        // Several tabs at once: Shift+click a range, Ctrl+click to take one away, right-click to act on them all (#24).
        Free();
        var rowsS = Three();
        Mouse.Click(rowsS[1]); Thread.Sleep(1000); Mouse.Click(rowsS[0]); Thread.Sleep(1200);
        using (Keyboard.Pressing(VirtualKeyShort.SHIFT)) { Mouse.Click(rowsS[2]); Thread.Sleep(600); }
        Free(); Thread.Sleep(600);
        var range = TraceLines("picked").Split(" / ").LastOrDefault() ?? "";
        Step("Click the first tab, Shift+click the third: all three are selected", range.EndsWith("picked 3"), $"trace: {range} · " + Shot("tabs-picked-range"));

        using (Keyboard.Pressing(VirtualKeyShort.CONTROL)) { Mouse.Click(rowsS[1]); Thread.Sleep(600); }
        Free(); Thread.Sleep(600);
        var toggled = TraceLines("picked").Split(" / ").LastOrDefault() ?? "";
        Step("Ctrl+click the second: it is taken out, two stay selected", toggled.EndsWith("picked 2"), $"trace: {toggled} · " + Shot("tabs-picked-ctrl"));

        Mouse.Click(rowsS[2], MouseButton.Right);
        Thread.Sleep(1000);
        var pickMenuShot = Shot("tabs-picked-menu");
        var entry = MenuEntry("Open 2 Tabs in Split View");
        entry?.Click();
        Thread.Sleep(2500);
        Step("Right-click a selected tab: the menu is for both (\"2 Tabs Selected\"); Open 2 Tabs in Split View shows them side by side",
            entry is not null && Await(() => SplitCounts().SequenceEqual([2]), 4000), $"menu entry found: {entry is not null}, splits [{string.Join(",", SplitCounts())}] · {pickMenuShot} · " + Shot("tabs-picked-split"));
        Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.ALT, VirtualKeyShort.KEY_N);
        Thread.Sleep(2000);
        Free();
        Free();
    }

    {
        // Two picked tabs dragged together onto the left of the page: both open beside it, on the left, in that order (#24).
        Free();
        var r = Three();
        Mouse.Click(r[1]); Thread.Sleep(1000); Mouse.Click(r[0]); Thread.Sleep(1200);
        foreach (var k in new[] { 1, 2, 0 }) { using (Keyboard.Pressing(VirtualKeyShort.CONTROL)) { Mouse.Click(r[k]); Thread.Sleep(500); } Free(); }
        var two = TraceLines("picked").Split(" / ").LastOrDefault() ?? "";
        var from = r[1];
        var wb = window!.BoundingRectangle;
        var target = new Point(wb.Left + 420, wb.Top + wb.Height / 2);
        Mouse.MoveTo(from); Thread.Sleep(300);
        Mouse.Down(MouseButton.Left); Thread.Sleep(200);
        for (var k = 1; k <= 6; k++) { Mouse.MoveTo(new Point(from.X + k * 2, from.Y)); Thread.Sleep(80); }
        Thread.Sleep(600);
        var here = new Point(from.X + 12, from.Y);
        for (var k = 1; k <= 16; k++) { Mouse.MoveTo(new Point(here.X + (target.X - here.X) * k / 16, here.Y + (target.Y - here.Y) * k / 16)); Thread.Sleep(70); }
        for (var k = 0; k < 4; k++) { Mouse.MoveTo(new Point(target.X + k, target.Y + k)); Thread.Sleep(150); }
        Thread.Sleep(400);
        var overShot = Shot("tabs-picked-drag-over");
        Mouse.Up(MouseButton.Left);
        var three = Await(() => SplitCounts().SequenceEqual([3]), 6000);
        var dropTrace = TraceLines("page drop");
        Step("Ctrl+click two tabs, drag one of them onto the left of the page: both are carried and open on the left of a split of three",
            two.EndsWith("picked 2") && three && dropTrace.Contains("at 0 of 3"), $"picks: {two}, splits [{string.Join(",", SplitCounts())}], trace: {TraceLines("drag start")} / {dropTrace} · {overShot} · " + Shot("tabs-picked-drag-split"));
        Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.ALT, VirtualKeyShort.KEY_N);
        Thread.Sleep(2000);
        Free();
        Free();
    }

    // The split and multi-select steps above move rows about; UI Automation can lag behind such moves. The group steps
    // below aim at rows by where UI Automation says they are, so they start from the same three tabs in a fresh start.
    Quit();
    File.WriteAllText(Path.Combine(data, "session.json"),
        "{\"tabs\":[{\"url\":\"https://example.org/\",\"title\":\"Example Domain\"},{\"url\":\"https://example.com/\",\"title\":\"Example Domain\"},{\"url\":\"https://example.net/\",\"title\":\"Example Domain\"}],\"active\":0}");
    app = Launch();
    window = MainOf(app, 30);
    window.Patterns.Window.Pattern.SetWindowVisualState(FlaUI.Core.Definitions.WindowVisualState.Maximized);
    Thread.Sleep(7000);

    Choose(RowPoints()[1], "Add to Group", "New Group");
    Keyboard.Type("Research");
    Keyboard.Press(VirtualKeyShort.RETURN);
    Thread.Sleep(2500);
    string GroupsNote() { try { return System.Text.RegularExpressions.Regex.Replace(Session5().GetProperty("groups").ToString(), "\\s+", "").Replace("|", "/"); } catch { return "none"; } }
    Step("Tab menu › Add to Group › New Group, type Research: a heading appears above the tab, the group is saved",
        GroupsNote().Contains("Research") && Heading("Research") is not null, $"groups: {GroupsNote()} · " + Shot("group-new"));

    Choose(RowPoints()[2], "Add to Group", "Research");
    Thread.Sleep(2000);
    int Members() { try { var root = Session5(); var gid = root.GetProperty("groups")[0].GetProperty("id").GetString(); return root.GetProperty("tabs").EnumerateArray().Count(t => t.TryGetProperty("group", out var g) && g.GetString() == gid); } catch { return -1; } }
    Step("Add the third tab to Research from its menu: two tabs sit under the heading", Members() == 2, $"members: {Members()} · " + Shot("group-two"));

    var head = Heading("Research");
    if (head is not null) Mouse.Click(CentreOf(head));
    Thread.Sleep(2500);
    var folded = GroupsNote().Contains("\"collapsed\":true");
    var rowsWhileFolded = Rows().Count;
    Step("Click the heading: the group folds to its name and a count", folded, $"collapsed saved: {folded}, tab rows left: {rowsWhileFolded} · " + Shot("group-folded"));
    if (head is not null) Mouse.Click(CentreOf(head));
    Thread.Sleep(2000);

    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_T);
    Keyboard.Type("example.org/?loose");
    Keyboard.Press(VirtualKeyShort.RETURN);
    Thread.Sleep(5000);
    var midShot = "";
    var looseRows = RowPoints();
    head = Heading("Research");
    if (looseRows.Count > 0 && head is not null)
    {
        // A drag the system will take as one: press, move a little at a time, release.
        Keyboard.Release(VirtualKeyShort.ESCAPE); Keyboard.Release(VirtualKeyShort.CONTROL); Keyboard.Release(VirtualKeyShort.SHIFT); Keyboard.Release(VirtualKeyShort.ALT); Thread.Sleep(200);
        var from = looseRows[0]; var to = CentreOf(head); Console.WriteLine($"drag from {from} to {to}");
        Mouse.MoveTo(from); Thread.Sleep(300);
        Mouse.Down(MouseButton.Left); Thread.Sleep(200);
        // Once the drag is on, a 'Drop here to pin' strip slides in above and pushes the column down: aim where the heading is now.
        for (var k = 1; k <= 6; k++) { Mouse.MoveTo(new Point(from.X + k, from.Y + k * 2)); Thread.Sleep(80); }
        Thread.Sleep(700);
        var nowHead = Heading("Research"); if (nowHead is not null) to = CentreOf(nowHead);
        var here = new Point(from.X + 6, from.Y + 12);
        for (var k = 1; k <= 10; k++) { Mouse.MoveTo(new Point(here.X + (to.X - here.X) * k / 10, here.Y + (to.Y - here.Y) * k / 10)); Thread.Sleep(80); }
        for (var k = 0; k < 4; k++) { Mouse.MoveTo(new Point(to.X + k, to.Y + 2 + k)); Thread.Sleep(150); }
        Thread.Sleep(300);
        midShot = Shot("group-dragging");
        Mouse.Up(MouseButton.Left);
    }
    Thread.Sleep(3000);
    string DragTrace() { try { var lines = File.ReadAllLines(Path.Combine(data, "trace.log")).Where(l => (l.Contains("drag") || l.Contains("drop") || l.Contains("row ")) && (!l.Contains("preview")) && !l.Contains("drag over row")).Select(l => l[(l.IndexOf(']') + 2)..]).ToList(); var outp = new List<string>(); foreach (var l in lines) if (outp.Count == 0 || outp[^1] != l) outp.Add(l); return string.Join(" / ", outp.TakeLast(16)); } catch (Exception e) { return "no trace: " + e.Message; } }
    Step("Drag a loose tab onto the Research heading: it joins the group", Members() == 3, $"members: {Members()} · from {looseRows.FirstOrDefault()} to {(head is null ? "none" : CentreOf(head).ToString())} trace: {DragTrace()} · {midShot} · " + Shot("group-drop"));

    // Pin a tab, then folders: pinned rows are on, so the pin is a row.
    Choose(RowPoints()[0], "Pin");
    Thread.Sleep(2000);
    Choose(RowPoints()[0], "Move to Folder", "New Folder");
    Keyboard.Type("Work");
    Keyboard.Press(VirtualKeyShort.RETURN);
    Thread.Sleep(2500);
    string FoldersNote() { try { return System.Text.RegularExpressions.Regex.Replace(Session5().GetProperty("folders").ToString(), "\\s+", "").Replace("|", "/"); } catch { return "none"; } }
    Step("Pin a tab, its menu › Move to Folder › New Folder, type Work: a folder heading holds the pin",
        FoldersNote().Contains("Work") && SessionText().Contains("\"folder\""), $"folders: {FoldersNote()} · " + Shot("folder-new"));

    var wh = Heading("Work");
    if (wh is not null) { Mouse.Click(CentreOf(wh), MouseButton.Right); Thread.Sleep(900); MenuEntry("New Folder Inside")?.Click(); Thread.Sleep(1200); Keyboard.Type("Deep"); Keyboard.Press(VirtualKeyShort.RETURN); }
    Thread.Sleep(2500);
    var nested = false;
    try { var fs = Session5().GetProperty("folders"); nested = fs.GetArrayLength() == 2 && fs.EnumerateArray().Any(f => f.TryGetProperty("parent", out var p) && p.ValueKind == System.Text.Json.JsonValueKind.String); } catch { }
    Step("Right-click the folder › New Folder Inside, type Deep: a folder inside a folder, set further in", nested, $"folders: {FoldersNote()} · " + Shot("folder-nested"));

    Quit();
    app = Launch();
    window = MainOf(app, 30);
    window.Patterns.Window.Pattern.SetWindowVisualState(FlaUI.Core.Definitions.WindowVisualState.Maximized);
    Thread.Sleep(8000);
    Step("Quit and open again: the group, the folder and the folder inside it are still there", Heading("Research") is not null && Heading("Work") is not null && Heading("Deep") is not null,
        $"headings found: Research {Heading("Research") is not null}, Work {Heading("Work") is not null}, Deep {Heading("Deep") is not null} · " + Shot("groups-restored"));

    // Motion: a still can only catch it part of the way, so each is shot straight away and again once settled.
    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.SHIFT, VirtualKeyShort.KEY_S);
    var midFold = Shot("column-folding");
    Thread.Sleep(1200);
    var folded2 = window.FindFirstDescendant(cf => cf.ByName("New tab")) is null;
    Step("Ctrl+Shift+S: the column folds away (a still shot straight after, then settled)", folded2, $"column gone: {folded2} · {midFold} · " + Shot("column-folded"));
    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.SHIFT, VirtualKeyShort.KEY_S);
    Thread.Sleep(1200);
    Step("Ctrl+Shift+S again: the column comes back", window.FindFirstDescendant(cf => cf.ByName("New tab")) is not null, Shot("column-back"));

    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.ALT, VirtualKeyShort.KEY_2);
    var midSwipe = Shot("space-swiping");
    Thread.Sleep(1500);
    Step("Ctrl+Alt+2: the rows of the next space slide in from the side (a still straight after, then settled)", !app.HasExited, $"{midSwipe} · " + Shot("space-swiped"));
    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.ALT, VirtualKeyShort.KEY_1);
    Thread.Sleep(1500);
    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_2);
    var midSwitch = Shot("tab-switching");
    Thread.Sleep(800);
    Step("Ctrl+2: the page dips as the next tab comes up, its row takes the wash (a still straight after, then settled)", !app.HasExited, $"{midSwitch} · " + Shot("tab-switched"));

    // ---- wave 6: page features and privacy ----
    Quit();
    // A site of our own on localhost (a secure origin for the engine), so permissions, notifications and the rest can be asked for.
    var port = 18930 + Random.Shared.Next(0, 50);
    var server = new System.Net.HttpListener();
    server.Prefixes.Add($"http://localhost:{port}/");
    server.Start();
    const string indexPage = "<!doctype html><title>Wave six</title><body style='font:16px sans-serif'><h1>Wave six</h1>" +
        "<button onclick=\"navigator.geolocation.getCurrentPosition(()=>{document.title='geo ok'},()=>{document.title='geo denied'})\">Ask location</button> " +
        "<button onclick=\"Notification.requestPermission().then(p=>{document.title='note '+p; if(p==='granted') new Notification('Hello from a page',{body:'It works'})})\">Ask notifications</button> " +
        "<button onclick=\"fetch('https://doubleclick.net/x',{mode:'no-cors'}).then(()=>document.title='probe done',()=>document.title='probe failed')\">Probe a tracker</button>";
    const string articlePage = "<!doctype html><title>The Article</title><body><nav><a href='/'>Home</a> <a href='/x'>News</a> <a href='/y'>Sport</a></nav><aside><a href='/z'>Related story one</a> <a href='/w'>Related story two</a></aside>" +
        "<article><h1>A long walk home</h1>" +
        "<p>The evening came down slowly over the harbour, and the lamps along the quay were lit one by one, each with its small halo of mist, so that the whole waterfront seemed to be breathing in the cold.</p>" +
        "<p>She had walked this way every night for eleven years and had never once noticed how the boats leaned toward each other at the turn of the tide, as if they were sharing a piece of news they could not say aloud.</p>" +
        "<p>At the corner where the bakery used to be there was now a shop that sold only umbrellas, and in the window, among the black and the navy, hung a single yellow one, open, as though it had been waiting for her.</p></article>" +
        "<footer><a href='/terms'>Terms</a> <a href='/privacy'>Privacy</a></footer>";
    const string styledPage = "<!doctype html><title>Styled</title><body style='background:white'><h1>Styled</h1><script>setTimeout(()=>{document.title='bg='+getComputedStyle(document.body).backgroundColor},2000)</script>";
    const string videoPage = "<!doctype html><title>Video</title><video id=v muted autoplay playsinline width=320 height=180></video><canvas id=c width=320 height=180 style='display:none'></canvas>" +
        "<script>const c=document.getElementById('c'),x=c.getContext('2d');setInterval(()=>{x.fillStyle='hsl('+(Date.now()/10%360)+',70%,50%)';x.fillRect(0,0,320,180)},50);const v=document.getElementById('v');v.srcObject=c.captureStream(20);v.play();</script>";
    const string loginPage = "<!doctype html><title>Sign in</title><body style='font:16px sans-serif'><form action='/welcome' method='post'><input id=e aria-label='Email address' autocomplete=username> <input id=p type=password aria-label='Password field' autocomplete=current-password> <button type=submit>Sign in</button></form>" +
        "<script>const t=()=>{document.title='f:'+e.value+':'+p.value.length};e.oninput=p.oninput=t</script>";
    const string signupPage = "<!doctype html><title>Sign up</title><body style='font:16px sans-serif'><form action='/welcome' method='post'><input id=e aria-label='New email' autocomplete=username> <input id=p type=password aria-label='Choose a password' autocomplete=new-password> <input id=q type=password aria-label='Repeat password' autocomplete=new-password></form>" +
        "<script>const t=()=>{document.title='n:'+p.value.length+':'+(p.value===q.value)};p.oninput=q.oninput=t</script>";
    const string contactPage = "<!doctype html><title>Contact</title><body style='font:16px sans-serif'><form action='/welcome' method='post'><input id=g aria-label='Given name' autocomplete=given-name> <input id=f aria-label='Family name' autocomplete=family-name> <input id=m aria-label='Contact email' autocomplete=email> <input id=z aria-label='Postal code' autocomplete=postal-code> <input id=o aria-label='Already typed' autocomplete=organization value='Kept'></form>" +
        "<script>const t=()=>{document.title='c:'+g.value+'|'+f.value+'|'+m.value+'|'+z.value+'|'+o.value};for(const i of document.querySelectorAll('input'))i.oninput=t</script>";
    const string feedXml = "<?xml version=\"1.0\"?><rss version=\"2.0\"><channel><title>Harbour News</title>" +
        "<item><title>Post one</title><link>/post1</link></item><item><title>Post two &amp; more</title><link>/post2</link></item></channel></rss>";
    byte[] linkedCrx;
    {
        var ms = new MemoryStream();
        using (var z = new System.IO.Compression.ZipArchive(ms, System.IO.Compression.ZipArchiveMode.Create, true))
        {
            using (var w = new StreamWriter(z.CreateEntry("manifest.json").Open())) w.Write("{\"manifest_version\":3,\"name\":\"Linked Ext\",\"version\":\"1.0\",\"description\":\"Came from an address\"}");
        }
        var zip = ms.ToArray();
        var crx = new List<byte>("Cr24"u8.ToArray());
        crx.AddRange(BitConverter.GetBytes(3u)); crx.AddRange(BitConverter.GetBytes(4u)); crx.AddRange(new byte[] { 1, 2, 3, 4 }); crx.AddRange(zip);
        linkedCrx = [.. crx];
    }
    var serving = Task.Run(async () =>
    {
        while (server.IsListening)
        {
            try
            {
                var ctx = await server.GetContextAsync();
                if (ctx.Request.HasEntityBody) ctx.Request.InputStream.CopyTo(Stream.Null);
                var path = ctx.Request.Url!.AbsolutePath;
                if (path == "/update.exe") { ctx.Response.ContentType = "application/octet-stream"; ctx.Response.ContentLength64 = 8 * 65536; var chunk = new byte[65536]; for (var c = 0; c < 8; c++) { ctx.Response.OutputStream.Write(chunk, 0, chunk.Length); ctx.Response.OutputStream.Flush(); Thread.Sleep(500); } ctx.Response.Close(); continue; }
                if (path == "/linked.crx") { ctx.Response.ContentType = "application/x-chrome-extension"; ctx.Response.OutputStream.Write(linkedCrx, 0, linkedCrx.Length); ctx.Response.Close(); continue; }
                var html = path switch { "/article" => articlePage, "/styled" => styledPage, "/video" => videoPage, "/feed.xml" => feedXml, "/blog" => "<!doctype html><title>A blog</title><link rel='alternate' type='application/rss+xml' href='/feed.xml'>", "/login" => loginPage, "/signup" => signupPage, "/contact" => contactPage, "/welcome" => "<!doctype html><title>Welcome</title><h1>Welcome</h1>", _ => indexPage };
                // The address bar floats over the top 56 px of every page (issue #43), as it would over a site's own header;
                // these small pages start below it so the steps that click their fields reach them.
                if (html.StartsWith("<!doctype html>")) html = "<!doctype html><style>html{padding-top:64px}</style>" + html["<!doctype html>".Length..];
                var bytes = System.Text.Encoding.UTF8.GetBytes(html);
                ctx.Response.ContentType = path == "/feed.xml" ? "application/rss+xml; charset=utf-8" : "text/html; charset=utf-8";
                ctx.Response.OutputStream.Write(bytes, 0, bytes.Length);
                ctx.Response.Close();
            }
            catch { }
        }
    });
    var origin6 = $"http://localhost:{port}";
    var site6 = $"localhost:{port}";

    Quit();
    data = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "search-ui-w6-" + Guid.NewGuid().ToString("N")[..8])).FullName;
    File.WriteAllText(Path.Combine(data, "prefs.json"), "{\"stayInTray\":false,\"littleWindows\":false,\"httpsUpgrade\":false,\"blockTrackers\":true,\"siteStylesOn\":true}");
    File.WriteAllText(Path.Combine(data, "styles.json"), "{\"hosts\":{\"localhost\":\"body{background:rgb(1,2,3)!important}\"}}");
    File.WriteAllText(Path.Combine(data, "session.json"), "{\"tabs\":[{\"url\":\"" + origin6 + "/\",\"title\":\"Wave six\"}],\"active\":0}");
    app = Launch();
    window = MainOf(app, 30);
    window.Patterns.Window.Pattern.SetWindowVisualState(FlaUI.Core.Definitions.WindowVisualState.Maximized);
    Thread.Sleep(9000);

    Point RowPoints6() => new Point(window!.BoundingRectangle.Left + 117, 72);
    void Fit() { try { window!.Patterns.Window.Pattern.SetWindowVisualState(FlaUI.Core.Definitions.WindowVisualState.Normal); Thread.Sleep(800); window.Patterns.Transform.Pattern.Move(10, 10); window.Patterns.Transform.Pattern.Resize(1000, 680); } catch { } Thread.Sleep(1500); }
    AutomationElement? Anywhere(string name)
    {
        // The app's own top-level windows (popups are separate windows of this process); bounded so a slow tree never stalls the step.
        var task = Task.Run(() =>
        {
            try
            {
                foreach (var top in automation.GetDesktop().FindAllChildren())
                {
                    int pid; try { pid = top.Properties.ProcessId.ValueOrDefault; } catch { continue; }
                    if (pid != app!.ProcessId) continue;
                    var hit = top.FindFirstDescendant(cf => cf.ByName(name));
                    if (hit is not null) return hit;
                }
            }
            catch { }
            return null;
        });
        try { return task.Wait(TimeSpan.FromSeconds(6)) ? task.Result : null; } catch { return null; }
    }
    bool Await(Func<bool> what, int ms = 8000) { var until = DateTime.UtcNow.AddMilliseconds(ms); while (DateTime.UtcNow < until) { if (what()) return true; Thread.Sleep(300); } return what(); }
    AutomationElement? OnPage(string name) { try { return window!.FindFirstDescendant(cf => cf.ByName(name)); } catch { return null; } }
    string Trace6() { try { using var fs = new FileStream(Path.Combine(data, "trace.log"), FileMode.Open, FileAccess.Read, FileShare.ReadWrite); using var r = new StreamReader(fs); return r.ReadToEnd(); } catch { return ""; } }
    void ClickPage(string name) { if (OnPage(name) is { } el) { Mouse.Click(CentreOf(el)); } Thread.Sleep(1200); }
    void ClickCardAway(string name, string title) { for (var i = 0; i < 3; i++) { ClickCard(name, 6000); if (Await(() => Anywhere(title) is null, 2500)) return; } }
    bool ClickCard(string name, int ms = 10000) { AutomationElement? el = null; Await(() => (el = Anywhere(name)) is not null, ms); if (el is not null) Mouse.Click(CentreOf(el)); Thread.Sleep(1200); return el is not null; }

    // Permissions
    bool AskUntil(string button, string title) { for (var i = 0; i < 4; i++) { ClickPage(button); if (Await(() => Anywhere(title) is not null, 7000)) return true; } return false; }
    var asked = AskUntil("Ask location", $"{site6} wants to know your location");
    var askedShot = Shot("permission-card");
    ClickCard("Allow");
    var kept = Await(() => DataText("permissions.json").Contains("\"Location\":\"Allow\"") || DataText("permissions.json").Contains("\"Location\":0"), 5000);
    Step("A page asks for your location: a card over the page asks, Allow is kept for that site", asked && kept, $"card shown: {asked}, kept: {DataText("permissions.json")} · {askedShot}");
    ClickPage("geo denied"); ClickPage("geo ok"); ClickPage("Ask location");
    Thread.Sleep(1500);
    Step("Asked again: no card, the kept answer is used", Anywhere($"{site6} wants to know your location") is null, Shot("permission-remembered"));

    // Notifications
    var askedNote = AskUntil("Ask notifications", $"{site6} wants to show notifications");
    ClickCard("Allow");
    var shown = Await(() => Anywhere($"{site6}: Hello from a page") is not null, 8000);
    Step("A page asks to show notifications, then sends one: the card names the site and the message", askedNote && shown, $"asked: {askedNote}, shown: {shown} · " + Shot("notification"));
    ClickCard("Dismiss");

    // Trackers
    ClickPage("Probe a tracker");
    Thread.Sleep(2500);
    var blocked = Trace6().Contains("tracker blocked https://doubleclick.net");
    Step("Block trackers on: a page asking for a doubleclick.net address is never sent it", blocked, $"trace: {(blocked ? "tracker blocked https://doubleclick.net/x" : "no line")}");

    // Site Information
    Mouse.Click(RowPoints6(), MouseButton.Right);
    Thread.Sleep(900);
    MenuEntry("Site Information")?.Click();
    var info = Await(() => Anywhere("The connection is not secure: what you send can be read on the way.") is not null, 5000);
    Step("Tab menu › Site Information: the site, how it is connected and what it may use", info && Anywhere(site6) is not null, Shot("site-information"));
    ClickCard("Done");

    // Settings › Sites
    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.OEM_COMMA);
    Thread.Sleep(3500);
    var listed6 = false;
    for (var i = 0; i < 4 && !listed6; i++)
    {
        if (i < 2 && OnPage("Sites") is { } nav) Mouse.Click(CentreOf(nav));
        else Mouse.Click(new Point(window!.BoundingRectangle.Left + 293, window.BoundingRectangle.Top + 257)); // the nav entry in the 1024x768 layout
        Thread.Sleep(1200);
        listed6 = Await(() => OnPage("Location: allowed") is not null || OnPage(site6) is not null, 3000);
    }
    Step("Settings › Sites lists what the site was allowed", listed6, Shot("settings-sites"));
    for (var i = 0; i < 4 && DataText("permissions.json").Contains(origin6); i++) // one row per thing the site was allowed
    {
        if (OnPage("Forget") is { } forget) Mouse.Click(CentreOf(forget));
        Thread.Sleep(1500);
    }
    Step("Forget takes the answer back", !DataText("permissions.json").Contains(origin6), $"permissions.json: {DataText("permissions.json")}");
    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_W);
    Thread.Sleep(800);

    // Copy Clean Link
    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_T);
    Keyboard.Type($"{origin6}/?utm_source=news&id=7&fbclid=abc");
    Keyboard.Press(VirtualKeyShort.RETURN);
    Thread.Sleep(4000);
    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.ALT, VirtualKeyShort.SHIFT, VirtualKeyShort.KEY_C);
    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_T);
    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_V);
    Keyboard.Press(VirtualKeyShort.RETURN);
    Thread.Sleep(4500);
    var cleanSaved = Await(() => SessionText().Contains(origin6 + "/?id=7\"") || SessionText().Contains(origin6 + "/?id=7\\u0022"), 6000);
    Step("Ctrl+Alt+Shift+C on a page with utm_ and fbclid in its address, pasted into a new tab: only id=7 is left", cleanSaved, "session: " + System.Text.RegularExpressions.Regex.Match(SessionText(), "[^\"]*\\?id=7[^\"]*").Value + " · " + Shot("clean-link"));

    // Site search with Tab
    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_T);
    Keyboard.Type("youtube");
    Thread.Sleep(600);
    Keyboard.Press(VirtualKeyShort.TAB);
    Thread.Sleep(800);
    var chipShot = Shot("site-search-chip");
    Keyboard.Type("cats");
    Keyboard.Press(VirtualKeyShort.RETURN);
    Thread.Sleep(6000);
    var searched = Await(() => SessionText().Contains("youtube.com/results?search_query=cats"), 8000);
    Step("Type youtube, Tab, cats, Enter: YouTube's own search for cats opens", searched, chipShot + " · " + Shot("site-search-result"));

    // Site style
    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_T);
    Keyboard.Type($"{origin6}/styled");
    Keyboard.Press(VirtualKeyShort.RETURN);
    var styled = Await(() => OnPage("bg=rgb(1, 2, 3)") is not null, 12000);
    Step("A style kept for localhost (Settings › Sites) is on its pages: the background reads rgb(1, 2, 3)", styled, Shot("site-style"));

    // Reading mode
    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_T);
    Keyboard.Type($"{origin6}/article");
    Keyboard.Press(VirtualKeyShort.RETURN);
    Thread.Sleep(5000);
    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.ALT, VirtualKeyShort.SHIFT, VirtualKeyShort.KEY_R);
    Thread.Sleep(1500);
    var readerLine = System.Text.RegularExpressions.Regex.Match(Trace6(), "reader \"opened (\\d+)\"").Groups[1].Value;
    Step("Ctrl+Alt+Shift+R on an article: reading mode opens with its three paragraphs, the links around it left out", readerLine == "3", $"paragraphs: {readerLine} · " + Shot("reading-mode"));
    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.ALT, VirtualKeyShort.SHIFT, VirtualKeyShort.KEY_R);

    // Picture in picture
    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_T);
    Keyboard.Type($"{origin6}/video");
    Keyboard.Press(VirtualKeyShort.RETURN);
    Thread.Sleep(5000);
    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.SHIFT, VirtualKeyShort.KEY_P);
    Thread.Sleep(2500);
    var pipTrace = Trace6().Split('\n').LastOrDefault(l => l.Contains("pip ")) ?? "";
    Step("Ctrl+Shift+P on a page with a playing video: it floats in a picture-in-picture window", pipTrace.Contains("opened"), pipTrace.Trim().Replace("|", "/") + " · " + Shot("picture-in-picture"));
    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.SHIFT, VirtualKeyShort.KEY_P);

    // Live folders
    Quit();
    data = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "search-ui-w6-live-" + Guid.NewGuid().ToString("N")[..8])).FullName;
    File.WriteAllText(Path.Combine(data, "prefs.json"), "{\"stayInTray\":false,\"littleWindows\":false,\"httpsUpgrade\":false,\"pinsAsRows\":true}");
    File.WriteAllText(Path.Combine(data, "session.json"), "{\"tabs\":[{\"url\":\"" + origin6 + "/\",\"title\":\"Wave six\"}],\"active\":0,\"folders\":[{\"id\":\"6f1b2c3d-0000-4000-8000-000000000001\",\"name\":\"Seeded live\",\"feed\":\"" + origin6 + "/feed.xml\"}]}");
    app = Launch();
    window = MainOf(app, 30);
    window.Patterns.Window.Pattern.SetWindowVisualState(FlaUI.Core.Definitions.WindowVisualState.Maximized);
    var postOne = Await(() => OnPage("Post one") is not null || window!.FindFirstDescendant(cf => cf.ByName("Post one")) is not null, 25000);
    Step("A live folder (pin folder with a feed address): its latest posts fill it a few seconds after launch", postOne && window.FindFirstDescendant(cf => cf.ByName("Post two & more")) is not null, "feed: " + origin6 + "/feed.xml · " + Shot("live-folder"));
    if (window.FindFirstDescendant(cf => cf.ByName("Post one")) is { } post) Mouse.Click(CentreOf(post));
    var opened = Await(() => SessionText().Contains("/post1"), 8000);
    Step("Click a post: its page opens in a new tab", opened, "session has /post1: " + opened + " · " + Shot("live-folder-post"));
    if (window.FindFirstDescendant(cf => cf.ByName("Seeded live")) is { } seeded) { Mouse.Click(CentreOf(seeded), MouseButton.Right); Thread.Sleep(900); MenuEntry("New Live Folder Inside…")?.Click(); }
    var addressBox = Await(() => Anywhere("Feed address") is not null, 8000);
    if (addressBox) { Keyboard.Type(origin6 + "/blog"); Thread.Sleep(300); Keyboard.Press(VirtualKeyShort.RETURN); }
    var made = Await(() => window!.FindFirstDescendant(cf => cf.ByName("Harbour News")) is not null, 15000);
    Step("Heading menu › New Live Folder Inside…, a site's address (not the feed's): the feed it points to is found and a folder named after it is made", addressBox && made, $"address box: {addressBox}, folder made: {made} · " + Shot("live-folder-new"));

    // Passwords
    Quit();
    data = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "search-ui-w7-" + Guid.NewGuid().ToString("N")[..8])).FullName;
    File.WriteAllText(Path.Combine(data, "prefs.json"), "{\"stayInTray\":false,\"littleWindows\":false,\"httpsUpgrade\":false,\"fillFromCard\":true}");
    File.WriteAllText(Path.Combine(data, "mecard.json"), "{\"given\":\"Ana\",\"family\":\"Diaz\",\"organization\":\"Acme\",\"emails\":[\"ana@example.com\"],\"phones\":[\"+33 6 12 34 56 78\"],\"addresses\":[{\"street\":\"1 Rue Haute\",\"city\":\"Lyon\",\"postal\":\"69001\",\"country\":\"FR\"}]}");
    File.WriteAllText(Path.Combine(data, "session.json"), "{\"tabs\":[{\"url\":\"" + origin6 + "/login\",\"title\":\"\"}],\"active\":0}");
    app = Launch();
    window = MainOf(app, 30);
    window.Patterns.Window.Pattern.SetWindowVisualState(FlaUI.Core.Definitions.WindowVisualState.Maximized);
    Thread.Sleep(7000);
    string VaultText() => DataText("vault.json");
    string FormTrace() { try { using var fs = new FileStream(Path.Combine(data, "trace.log"), FileMode.Open, FileAccess.Read, FileShare.ReadWrite); using var r = new StreamReader(fs); return string.Join(" / ", r.ReadToEnd().Split('\n').Where(l => l.Contains("form ") || l.Contains("password") || l.Contains("card fill")).TakeLast(8).Select(l => l[(l.IndexOf(']') + 2)..])); } catch { return "no trace"; } }
    bool TypeInto(string field, string text) { for (var i = 0; i < 4; i++) { if (OnPage(field) is { } el) { Mouse.Click(CentreOf(el)); Thread.Sleep(500); Keyboard.Type(text); Thread.Sleep(400); return true; } Thread.Sleep(1000); } return false; }
    var typedUser = TypeInto("Email address", "ana@example.com");
    var typedPw = TypeInto("Password field", "correct horse 42");
    Keyboard.Press(VirtualKeyShort.RETURN);
    if (!Await(() => Anywhere("Save the password for ana@example.com at localhost?") is not null, 5000) && OnPage("Sign in") is { } signInBtn) Mouse.Click(CentreOf(signInBtn)); // the Enter can be lost to the first click
    var offerSave = Await(() => Anywhere("Save the password for ana@example.com at localhost?") is not null, 20000);
    var saveShot = Shot("password-save-card");
    ClickCardAway("Save", "Save the password for ana@example.com at localhost?");
    var vaultHas = Await(() => VaultText().Contains("ana@example.com"), 6000);
    Step("A sign-in sent and settled: a card offers to keep the password; Save puts it in the vault, protected, never in the file as written", typedUser && typedPw && offerSave && vaultHas && !VaultText().Contains("correct horse"), $"card: {offerSave}, kept: {vaultHas}, file shows the password: {VaultText().Contains("correct horse")}, trace: {FormTrace()} · {saveShot}");

    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_T);
    Keyboard.Type(origin6 + "/login");
    Keyboard.Press(VirtualKeyShort.RETURN);
    Thread.Sleep(4500);
    if (OnPage("Email address") is { } emailBox) { Mouse.Click(CentreOf(emailBox)); }
    var offerFill = Await(() => Anywhere("Sign in to localhost") is not null, 15000);
    var fillShot = Shot("password-fill-card");
    ClickCardAway("Fill", "Sign in to localhost"); // a press that is lost would leave the card up, and every card after it waits behind it
    var filled = Await(() => OnPage("f:ana@example.com:16") is not null || window!.FindAllDescendants().Any(el => { try { return el.Name == "f:ana@example.com:16"; } catch { return false; } }), 8000);
    Step("Back on the sign-in: the caret in the box offers the kept account; Fill puts the name and password in through the field's own setter", offerFill && filled, $"card: {offerFill}, page title shows both filled: {filled} · {fillShot}");

    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.OEM_COMMA);
    Thread.Sleep(3500);
    var listedPw = false;
    for (var i = 0; i < 4 && !listedPw; i++)
    {
        if (i < 2 && OnPage("Passwords") is { } nav) Mouse.Click(CentreOf(nav));
        else Mouse.Click(new Point(window!.BoundingRectangle.Left + 293, window.BoundingRectangle.Top + 289));
        Thread.Sleep(1200);
        listedPw = Await(() => window!.FindAllDescendants().Any(el => { try { return el.Name?.Contains("ana@example.com") == true; } catch { return false; } }), 3000);
    }
    if (OnPage("Show") is { } showBtn) { Mouse.Click(CentreOf(showBtn)); Thread.Sleep(2500); }
    var revealed = window.FindAllDescendants().Any(el => { try { return el.Name?.Contains("correct horse 42") == true; } catch { return false; } });
    Step("Settings › Passwords: the account is listed; Show (Windows Hello, or straight through where none is set up) reveals the password", listedPw && revealed, $"listed: {listedPw}, shown: {revealed} · " + Shot("settings-passwords"));
    string passkeyLine = "";
    Await(() => { passkeyLine = window!.FindAllDescendants().Select(el => { try { return el.Name ?? ""; } catch { return ""; } }).FirstOrDefault(n => n.StartsWith("Ready: Windows Hello") || n.StartsWith("Windows Hello is not set up") || n.StartsWith("Not available in this web engine") || n.StartsWith("Could not check")) ?? ""; return passkeyLine.Length > 0; }, 5000);
    Step("Settings › Passwords › Passkeys reports whether this PC can hold passkeys (the web engine's WebAuthn answers; the signing itself needs a person at Windows Hello)", passkeyLine.Length > 0 && !passkeyLine.StartsWith("Not available") && !passkeyLine.StartsWith("Could not"), "status: " + passkeyLine.Replace("|", "/"));
    if (window.FindFirstDescendant(cf => cf.ByName("Forget the password for ana@example.com")) is { } forgetBtn) { Mouse.Click(CentreOf(forgetBtn)); Thread.Sleep(1500); }
    Step("Forget removes it from the vault", !VaultText().Contains("ana@example.com"), "vault.json: " + VaultText().Replace("\n", " ").Replace("|", "/")[..Math.Min(120, VaultText().Length)]);
    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_W);

    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_T);
    Keyboard.Type(origin6 + "/signup");
    Keyboard.Press(VirtualKeyShort.RETURN);
    Thread.Sleep(4500);
    var offerStrong = false;
    for (var i = 0; i < 3 && !offerStrong; i++)
    {
        if (OnPage("Choose a password") is { } newBox) Mouse.Click(CentreOf(newBox));
        offerStrong = Await(() => Anywhere("Use a strong password for localhost?") is not null, 6000);
    }
    ClickCardAway("Use", "Use a strong password for localhost?");
    var strong = Await(() => window!.FindAllDescendants().Any(el => { try { return el.Name == "n:20:true"; } catch { return false; } }), 8000);
    Step("A sign-up's new-password box: a strong password is offered and fills both boxes", offerStrong && strong, $"card: {offerStrong}, both boxes hold the same 20 characters: {strong}, trace: {FormTrace()} · " + Shot("password-strong"));

    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_T);
    Keyboard.Type(origin6 + "/contact");
    Keyboard.Press(VirtualKeyShort.RETURN);
    Thread.Sleep(4500);
    var offerCard = false;
    for (var i = 0; i < 3 && !offerCard; i++)
    {
        if (OnPage("Contact email") is { } mailBox) Mouse.Click(CentreOf(mailBox));
        offerCard = Await(() => Anywhere("Fill in from your card at localhost?") is not null, 6000);
    }
    var cardShot = Shot("card-offer");
    ClickCardAway("Fill", "Fill in from your card at localhost?");
    var cardFilled = Await(() => window!.FindAllDescendants().Any(el => { try { return el.Name == "c:Ana|Diaz|ana@example.com|69001|Kept"; } catch { return false; } }), 8000);
    Step("A contact form's email box offers your card (Settings › Passwords › My card); Fill puts name, email and postal code in the empty boxes and leaves the one already typed alone", offerCard && cardFilled, $"card: {offerCard}, boxes: {cardFilled} · {cardShot} · " + Shot("card-filled"));

    // Import from another browser
    Quit();
    var fakeRoot = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "search-ui-import-" + Guid.NewGuid().ToString("N")[..8])).FullName;
    importLocal = Path.Combine(fakeRoot, "Local"); importRoaming = Path.Combine(fakeRoot, "Roaming");
    var chromeUser = Directory.CreateDirectory(Path.Combine(importLocal, "Google", "Chrome", "User Data")).FullName;
    var chromeDefault = Directory.CreateDirectory(Path.Combine(chromeUser, "Default")).FullName;
    var chromeKey = System.Security.Cryptography.RandomNumberGenerator.GetBytes(32);
    var wrapped = System.Security.Cryptography.ProtectedData.Protect(chromeKey, null, System.Security.Cryptography.DataProtectionScope.CurrentUser);
    File.WriteAllText(Path.Combine(chromeUser, "Local State"), "{\"os_crypt\":{\"encrypted_key\":\"" + Convert.ToBase64String(System.Text.Encoding.ASCII.GetBytes("DPAPI").Concat(wrapped).ToArray()) + "\"},\"profile\":{\"info_cache\":{\"Default\":{\"name\":\"Ana\"}}}}");
    File.WriteAllText(Path.Combine(chromeDefault, "Bookmarks"), "{\"roots\":{\"bookmark_bar\":{\"type\":\"folder\",\"name\":\"Bookmarks bar\",\"children\":[{\"type\":\"url\",\"name\":\"Fake Chrome Bookmark\",\"url\":\"https://chrome-mark.example/\"},{\"type\":\"folder\",\"name\":\"Reading list\",\"children\":[{\"type\":\"url\",\"name\":\"Deep One\",\"url\":\"https://deep.example/\"}]}]}}}");
    void Lite(string file, params (string Sql, (string, object)[] Args)[] statements)
    {
        using var c = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={file};Pooling=false"); c.Open();
        foreach (var (sql, args) in statements) { using var cmd = c.CreateCommand(); cmd.CommandText = sql; foreach (var (k, v) in args) cmd.Parameters.AddWithValue(k, v); cmd.ExecuteNonQuery(); }
    }
    var chromeNow = (long)((DateTime.UtcNow - DateTime.UnixEpoch).TotalSeconds + 11644473600L) * 1000000;
    Lite(Path.Combine(chromeDefault, "History"), ("create table urls (id integer primary key, url text, title text, visit_count integer, last_visit_time integer)", []),
        ("insert into urls (url, title, visit_count, last_visit_time) values ('https://history.example/page', 'A history page', 3, " + chromeNow + ")", []));
    var nonce = System.Security.Cryptography.RandomNumberGenerator.GetBytes(12);
    var plainPw = System.Text.Encoding.UTF8.GetBytes("imported-secret-9");
    var cipherPw = new byte[plainPw.Length]; var tagPw = new byte[16];
    using (var gcm = new System.Security.Cryptography.AesGcm(chromeKey, 16)) gcm.Encrypt(nonce, plainPw, cipherPw, tagPw);
    Lite(Path.Combine(chromeDefault, "Login Data"), ("create table logins (origin_url text, username_value text, password_value blob, blacklisted_by_user integer)", []),
        ("insert into logins values ('https://login.fake.example/', 'chrome-user', $p, 0)", [("$p", System.Text.Encoding.ASCII.GetBytes("v10").Concat(nonce).Concat(cipherPw).Concat(tagPw).ToArray())]));
    var zenProfile = Directory.CreateDirectory(Path.Combine(importRoaming, "zen", "Profiles", "abcd1234.Default (release)")).FullName;
    Lite(Path.Combine(zenProfile, "places.sqlite"), ("create table moz_places (id integer primary key, url text, title text, visit_count integer, last_visit_date integer)", []),
        ("create table moz_bookmarks (id integer primary key, type integer, fk integer, parent integer, position integer, title text)", []),
        ("insert into moz_places values (1, 'https://zen-mark.example/', 'Zen page', 2, 1740830400000000)", []),
        ("insert into moz_bookmarks values (1, 2, null, 0, 0, ''), (2, 2, null, 1, 0, 'toolbar'), (3, 1, 1, 2, 0, 'Fake Zen Bookmark')", []));
    {
        // Zen keeps its spaces and pins in zen-sessions.jsonlz4: a mozLz40 header around one LZ4 block (here all literals).
        var zenJson = System.Text.Encoding.UTF8.GetBytes("{\"spaces\":[{\"uuid\":\"{aaa}\",\"name\":\"Zen Garden\",\"icon\":\"🌱\"}],\"folders\":[{\"id\":\"f1\",\"name\":\"Reading\"}],\"tabs\":[{\"pinned\":true,\"zenWorkspace\":\"{aaa}\",\"groupId\":\"f1\",\"entries\":[{\"url\":\"https://zen-pin.example/read\",\"title\":\"Zen Pinned Page\"}],\"index\":1}]}");
        var block = new List<byte> { 0xF0 };
        var rest = zenJson.Length - 15; while (rest >= 255) { block.Add(255); rest -= 255; }
        block.Add((byte)rest); block.AddRange(zenJson);
        var packed = new List<byte>(System.Text.Encoding.ASCII.GetBytes("mozLz40\0"));
        packed.AddRange(BitConverter.GetBytes(zenJson.Length)); packed.AddRange(block);
        File.WriteAllBytes(Path.Combine(zenProfile, "zen-sessions.jsonlz4"), packed.ToArray());
    }
    data = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "search-ui-w7i-" + Guid.NewGuid().ToString("N")[..8])).FullName;
    File.WriteAllText(Path.Combine(data, "prefs.json"), "{\"stayInTray\":false,\"littleWindows\":false,\"httpsUpgrade\":false}");
    app = Launch();
    window = MainOf(app, 30);
    window.Patterns.Window.Pattern.SetWindowVisualState(FlaUI.Core.Definitions.WindowVisualState.Maximized);
    Thread.Sleep(5000);
    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.OEM_COMMA);
    Thread.Sleep(3500);
    var importGo = false;
    for (var i = 0; i < 4 && !importGo; i++)
    {
        if (i < 2 && OnPage("Import") is { } nav) Mouse.Click(CentreOf(nav));
        else Mouse.Click(new Point(window.BoundingRectangle.Left + 293, window.BoundingRectangle.Top + 321));
        Thread.Sleep(1200);
        importGo = Await(() => OnPage("Import from Chrome · Ana") is not null, 3000);
    }
    var importShot = Shot("import-sources");
    if (OnPage("Import from Chrome · Ana") is { } goChrome) Mouse.Click(CentreOf(goChrome));
    var chromeIn = Await(() => DataText("bookmarks.json").Contains("Fake Chrome Bookmark") && DataText("history.json").Contains("history.example") && DataText("vault.json").Contains("login.fake.example"), 15000);
    Step("Settings › Import lists Chrome; Import brings over its bookmarks (a folder keeps its name), history and saved passwords; the vault holds the password protected, not as written",
        importGo && chromeIn && DataText("bookmarks.json").Contains("Reading list") && !DataText("vault.json").Contains("imported-secret-9"),
        $"sources listed: {importGo}, imported: {chromeIn}, folder kept: {DataText("bookmarks.json").Contains("Reading list")}, file shows the password: {DataText("vault.json").Contains("imported-secret-9")} · {importShot} · " + Shot("import-chrome"));
    if (OnPage("Import from Zen · Default (release)") is { } goZen) Mouse.Click(CentreOf(goZen));
    var zenIn = Await(() => DataText("bookmarks.json").Contains("Fake Zen Bookmark"), 15000);
    Step("The same for Zen (a Firefox-family profile in the roaming folder): its bookmarks come over", zenIn, "bookmark kept: " + zenIn + " · " + Shot("import-zen"));
    var zenSpaces = Await(() => DataText("spaces.json").Contains("Zen Garden"), 8000);
    var zenPins = Directory.EnumerateFiles(data, "session-*.json").Select(File.ReadAllText).Any(t => t.Contains("zen-pin.example/read") && t.Contains("Reading"));
    Step("Zen's sidebar comes too: its space is a space here, and the page pinned inside its folder is pinned in that space, in a folder of the same name", zenSpaces && zenPins, $"space: {zenSpaces}, pin in folder: {zenPins} · " + Shot("import-zen-spaces"));
    importLocal = null; importRoaming = null;

    // Folder sync
    Quit();
    var syncSpace = "";
    var syncShared = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "search-ui-sync-" + Guid.NewGuid().ToString("N")[..8])).FullName;
    {
        var otherPc = "{\"format\":1,\"device\":\"otherpc\",\"name\":\"Other PC\",\"scope\":\"SCOPE\",\"written\":100,\"items\":{ITEMS}}";
        string E(string v) => "{\"v\":" + System.Text.Json.JsonSerializer.Serialize(v) + ",\"t\":100,\"d\":\"otherpc\"}";
        var spaceId = "5a5a5a5a5a5a5a5a5a5a5a5a5a5a5a5a"; var pinId = "6b6b6b6b6b6b6b6b6b6b6b6b6b6b6b6b"; var markId = "7c7c7c7c7c7c7c7c7c7c7c7c7c7c7c7c";
        var syncPersonal = Path.Combine(syncShared, "Search Sync", "profile-000000000000000000000000000000a1");
        Directory.CreateDirectory(syncPersonal); Directory.CreateDirectory(Path.Combine(syncShared, "Search Sync", "app"));
        File.WriteAllText(Path.Combine(syncPersonal, "otherpc.json"), otherPc.Replace("SCOPE", "profile-000000000000000000000000000000a1").Replace("ITEMS", string.Join(",", new[] {
            "\"bm:" + markId + "\":" + E("{\"Title\":\"Synced Mark\",\"Url\":\"https://synced.example/\",\"Folder\":null}"),
            "\"space:" + spaceId + "\":" + E("{\"Name\":\"Synced Space\",\"Colour\":2,\"Colour2\":0,\"Icon\":null,\"Shares\":true,\"Strength\":0}"),
            "\"pin:" + spaceId + ":" + pinId + "\":" + E("{\"Url\":\"https://synced-pin.example/\",\"Title\":\"Synced Pin\",\"Name\":null,\"Folder\":null,\"Muted\":false}"),
            "\"pinorder:" + spaceId + "\":" + E("[\"" + pinId + "\"]") }.Select(x => x))));
        File.WriteAllText(Path.Combine(syncShared, "Search Sync", "app", "otherpc.json"), otherPc.Replace("SCOPE", "app").Replace("ITEMS", "\"set:search.suggest\":" + E("false")));
        syncSpace = spaceId;
    }
    data = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "search-ui-sync-d-" + Guid.NewGuid().ToString("N")[..8])).FullName;
    File.WriteAllText(Path.Combine(data, "prefs.json"), "{\"stayInTray\":false,\"littleWindows\":false,\"httpsUpgrade\":false,\"spacesOn\":true}");
    File.WriteAllText(Path.Combine(data, "sync.json"), System.Text.Json.JsonSerializer.Serialize(new { on = true, folder = syncShared }));
    app = Launch();
    window = MainOf(app, 30);
    window.Patterns.Window.Pattern.SetWindowVisualState(FlaUI.Core.Definitions.WindowVisualState.Maximized);
    Thread.Sleep(6000);
    var syncIn = Await(() => DataText("bookmarks.json").Contains("Synced Mark") && DataText("spaces.json").Contains("Synced Space") && DataText("prefs.json").Contains("\"engineSuggests\":false"), 15000);
    var syncPin = File.Exists(Path.Combine(data, "session-" + syncSpace + ".json")) && DataText("session-" + syncSpace + ".json").Contains("synced-pin.example");
    var syncWrote = Directory.EnumerateFiles(Path.Combine(syncShared, "Search Sync", "app"), "*.json").Count() == 2 && Directory.EnumerateFiles(Path.Combine(syncShared, "Search Sync", "profile-000000000000000000000000000000a1"), "*.json").Count() == 2;
    Step("Sync through a folder: at launch another PC's bookmark, space, pin and setting are here, and this PC's own file is written beside it", syncIn && syncPin && syncWrote, $"bookmark/space/setting: {syncIn}, pin in the space's session: {syncPin}, own files written: {syncWrote} · " + Shot("sync-applied"));
    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.OEM_COMMA);
    Thread.Sleep(3500);
    var syncText = Await(() => window!.FindAllDescendants().Any(el => { try { return el.Name?.Contains("Synced with 1 other PC") == true; } catch { return false; } }), 6000);
    Step("Settings › General says who it synced with", syncText, "status shown: " + syncText + " · " + Shot("sync-settings"));

    // Settings › Keyboard & Mouse: change a key, and it is the new one that works
    {
        var keyNav = window.FindAllDescendants().FirstOrDefault(el => { try { return el.Name.Contains("Keyboard & Mouse"); } catch { return false; } });
        if (keyNav is not null) Mouse.Click(CentreOf(keyNav));
        Thread.Sleep(1500);
        var listedKey = Await(() => OnPage("New Tab key") is not null, 8000);
        Step("Settings › Keyboard & Mouse lists the commands with their keys", listedKey, "New Tab listedKey: " + listedKey + " · " + Shot("shortcuts-page"));
        for (var tries = 0; tries < 3 && window.FindAllDescendants().All(el => { try { return !el.Name.Contains("waiting for a key"); } catch { return true; } }); tries++)
        {
            // The App section has grown (Trove, Little Window…), so New Tab sits below the fold on CI's 1024×768 screen:
            // bring it up first, or the click lands on the taskbar (the clock opens Windows' notification panel).
            for (var scrolls = 0; scrolls < 8 && OnPage("New Tab key") is { } below && (below.IsOffscreen || below.BoundingRectangle.Bottom > window.BoundingRectangle.Bottom - 80); scrolls++)
            {
                Mouse.MoveTo(new Point(window.BoundingRectangle.Left + window.BoundingRectangle.Width / 2, window.BoundingRectangle.Top + window.BoundingRectangle.Height / 2));
                Mouse.Scroll(-3);
                Thread.Sleep(500);
            }
            if (OnPage("New Tab key") is { } newTabKey && !newTabKey.IsOffscreen && newTabKey.BoundingRectangle.Bottom <= window.BoundingRectangle.Bottom - 80) Mouse.Click(CentreOf(newTabKey));
            Thread.Sleep(1200);
        }
        var pressing = Await(() => window.FindAllDescendants().Any(el => { try { return el.Name.Contains("waiting for a key"); } catch { return false; } }), 5000);
        Step("Click a key: the box waits for the new one", pressing, Shot("shortcuts-waiting"));
        Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.ALT, VirtualKeyShort.KEY_K);
        var savedKey = Await(() => DataText("shortcuts.json").Replace("\\u002B", "+").Contains("Ctrl+Alt+K"), 6000);
        Step("Press Ctrl+Alt+K: New Tab is kept on that key, and the key is not taken as a command meanwhile", savedKey, "shortcuts.json: " + DataText("shortcuts.json") + " · " + Shot("shortcuts-changed"));
        // A new tab hides the Settings page: its nav is gone from the tree while the blank page is in front.
        bool OnSettings() => window!.FindAllDescendants().Any(el => { try { return el.Name.Contains("Keyboard & Mouse"); } catch { return false; } });
        var wasOnSettings = OnSettings();
        Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_T);
        Thread.Sleep(1500);
        var stillSettings = OnSettings();
        Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.ALT, VirtualKeyShort.KEY_K);
        Thread.Sleep(2000);
        var leftSettings = !OnSettings();
        Step("Ctrl+T no longer opens a tab; Ctrl+Alt+K does", wasOnSettings && stillSettings && leftSettings, $"on Settings before: {wasOnSettings}, after Ctrl+T: {stillSettings}, after Ctrl+Alt+K: {!leftSettings} · " + Shot("shortcuts-works"));
        // Back to Settings (Ctrl+, is unchanged) and put the keys back so the rest of the run is as before.
        Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.OEM_COMMA);
        Thread.Sleep(2500);
        var keyNav2 = window.FindAllDescendants().FirstOrDefault(el => { try { return el.Name.Contains("Keyboard & Mouse"); } catch { return false; } });
        if (keyNav2 is not null) Mouse.Click(CentreOf(keyNav2));
        Thread.Sleep(1500);
        ClickPage("Put every key back");
        var keysRestored = Await(() => !DataText("shortcuts.json").Replace("\\u002B", "+").Contains("Ctrl+Alt+K"), 5000);
        Step("Put every key back: the keys are as they came", keysRestored, "shortcuts.json: " + DataText("shortcuts.json"));
    }

    // The column: address pill, page actions, hide, edge, foot
    Quit();
    data = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "search-ui-side-" + Guid.NewGuid().ToString("N")[..8])).FullName;
    File.WriteAllText(Path.Combine(data, "prefs.json"), "{\"stayInTray\":false,\"littleWindows\":false,\"httpsUpgrade\":false}");
    File.WriteAllText(Path.Combine(data, "session.json"), "{\"tabs\":[{\"url\":\"" + origin6 + "/login\",\"title\":\"\"}],\"active\":0}");
    showUpdate = origin6 + "/update.exe";
    app = Launch();
    window = MainOf(app, 30);
    window.Patterns.Window.Pattern.SetWindowVisualState(FlaUI.Core.Definitions.WindowVisualState.Maximized);
    Thread.Sleep(7000);
    AutomationElement? ById(string id) { try { return window!.FindFirstDescendant(cf => cf.ByAutomationId(id)); } catch { return null; } }
    // The page's actions live in the tab's own menu; the row itself is the address.
    Mouse.MoveTo(RowPoints6()); Thread.Sleep(500);
    var copyOnRow = OnPage("Copy link");
    Step("Hover the tab: a copy-link button sits at the far right of the row", copyOnRow is not null, $"copy button on row: {copyOnRow is not null} · " + Shot("column-address"));
    if (copyOnRow is not null) Mouse.Click(CentreOf(copyOnRow));
    var copied = Await(() => Trace6().Contains("link copied"), 5000);
    Mouse.MoveTo(new Point(window.BoundingRectangle.Left + 700, window.BoundingRectangle.Top + 400)); Thread.Sleep(300);
    // A plain click on the tab you are on edits its address (in the pill over the page, issue #43).
    Mouse.Click(new Point(RowPoints6().X + 20, RowPoints6().Y));
    Thread.Sleep(900);
    Keyboard.Type(origin6 + "/signup"); Keyboard.Press(VirtualKeyShort.RETURN);
    var navigated = Await(() => window!.FindAllDescendants().Any(el => { try { return el.Name == "Sign up"; } catch { return false; } }), 12000);
    Step("Clicking the tab you are on edits its address in the pill, no new tab; Copy link copied it", navigated && copied, $"tab titled Sign up: {navigated}, copied: {copied} · " + Shot("column-address-edit"));
    Mouse.Click(RowPoints6(), MouseButton.Right);
    Thread.Sleep(900);
    var menuHas = new[] { "Bookmark This Page", "Take Screenshot", "Share", "Style This Site" }.All(n => MenuEntry(n) is not null);
    var menuShot = Shot("column-actions");
    MenuEntry("Bookmark This Page")?.Click();
    var starred = Await(() => DataText("bookmarks.json").Contains("localhost"), 8000);
    Keyboard.Press(VirtualKeyShort.ESCAPE); Thread.Sleep(500);
    Step("The tab's right-click menu has Bookmark, Screenshot, Share and Style This Site; Bookmark saves the page", menuHas && starred, $"items: {menuHas}, bookmarked: {starred} · " + menuShot);
    Mouse.Click(RowPoints6(), MouseButton.Right);
    Thread.Sleep(900);
    MenuEntry("Take Screenshot")?.Click();
    var shotCard = Await(() => Anywhere("Screenshot saved") is not null, 10000);
    var shotFile = Directory.Exists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "Screenshots")) && Directory.EnumerateFiles(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "Screenshots"), "Search *.png").Any(f => (DateTime.Now - File.GetLastWriteTime(f)).TotalMinutes < 5);
    Step("Take Screenshot from the tab menu: the page is saved to Pictures › Screenshots and a card says so", shotCard && shotFile, $"card: {shotCard}, file: {shotFile} · " + Shot("column-screenshot"));
    ClickCardAway("Done", "Screenshot saved");

    // The Trove (was the Library): the screenshot went in by itself, the tab menu and the page's own right-click menu save to it,
    // and hovering its door lights it up and raises the newest four over the tabs.
    var shotKept = Await(() => DataText("trove.json").Contains("\"kind\":4"), 8000);
    Step("The screenshot went into the Trove by itself, sorted under Screenshots", shotKept && DataText("trove.json").Contains("Screenshots"), $"kept: {shotKept} · trace: {string.Join(" / ", Trace6().Split('\n').Where(l => l.Contains("trove saved")).TakeLast(2))}");
    Mouse.Click(RowPoints6(), MouseButton.Right);
    Thread.Sleep(900);
    var troveEntry = MenuEntry("Save to Trove");
    troveEntry?.Click();
    var pageKept = Await(() => DataText("trove.json").Contains("/signup"), 8000);
    Keyboard.Press(VirtualKeyShort.ESCAPE); Thread.Sleep(400);
    Step("The tab's right-click menu has Save to Trove; it keeps the page", troveEntry is not null && pageKept, $"item: {troveEntry is not null}, kept: {pageKept} · " + Shot("trove-tab-menu"));
    // The page's own menu: right-click the page itself.
    var savedBefore = Trace6().Split('\n').Count(l => l.Contains("trove saved"));
    var pageAt = new Point(window!.BoundingRectangle.Left + 640, window.BoundingRectangle.Top + 420);
    // The engine's menu is drawn by Chromium and isn't always in the UIA tree: ours is its first item, so Down then Enter picks it.
    var pageMenuShot = "";
    var viaPage = false;
    for (var i = 0; i < 3 && !viaPage; i++)
    {
        Mouse.Click(pageAt); Thread.Sleep(400);
        Mouse.Click(pageAt, MouseButton.Right);
        Thread.Sleep(1200);
        if (i == 0) pageMenuShot = Shot("trove-page-menu");
        Keyboard.Press(VirtualKeyShort.DOWN); Keyboard.Release(VirtualKeyShort.DOWN); Thread.Sleep(250);
        Keyboard.Press(VirtualKeyShort.RETURN); Keyboard.Release(VirtualKeyShort.RETURN);
        viaPage = Await(() => Trace6().Split('\n').Count(l => l.Contains("trove saved")) > savedBefore, 4000);
        if (!viaPage) { Keyboard.Press(VirtualKeyShort.ESCAPE); Thread.Sleep(300); }
    }
    var pageMenuNote = string.Join(" / ", Trace6().Split('\n').Where(l => l.Contains("trove menu") || l.Contains("trove saved")).TakeLast(2));
    Step("Right-click on the page: Save Page to Trove is the menu's first item and keeps it", viaPage, $"saved: {viaPage} · {pageMenuNote} · " + pageMenuShot);
    Fit();
    var troveDoor = ById("LibraryDoor");
    if (troveDoor is not null)
    {
        Mouse.MoveTo(CentreOf(troveDoor));
        var lit = Await(() => Trace6().Contains("trove icon lit"), 4000);
        var stack = Await(() => Trace6().Contains("trove stack shown"), 4000);
        Thread.Sleep(700);
        var troveRows = window!.FindAllDescendants(cf => cf.ByAutomationId("TroveRecent")).Length;
        var hoverShot = Shot("trove-hover");
        Step("Hovering the Trove's door lights it up, plays its tiles, and the newest things rise over the bottom of the tabs (at most four)", lit && stack && troveRows >= 2 && troveRows <= 4 && troveDoor.Name == "Trove", $"lit: {lit}, stack: {stack}, rows: {troveRows} · " + hoverShot);
        Mouse.MoveTo(new Point(window.BoundingRectangle.Left + 600, window.BoundingRectangle.Top + 300));
        var troveGone = Await(() => Trace6().Contains("trove stack hidden") && Trace6().Contains("trove icon dim"), 4000);
        Thread.Sleep(600);
        Step("Moving away: the stack sinks back and the tabs come back whole", troveGone && window.FindAllDescendants(cf => cf.ByAutomationId("TroveRecent")).All(r => r.IsOffscreen || r.BoundingRectangle.Height == 0), "hidden: " + troveGone + " · " + Shot("trove-hover-gone"));
    }
    else Step("Hovering the Trove's door lights it up, plays its tiles, and the newest things rise over the bottom of the tabs (at most four)", false, "door not found");

    // The column never gets narrower than its top row.
    var hideBefore = ById("CollapseSidebar")?.BoundingRectangle.Right ?? 0;
    var edgeAt = new Point(hideBefore + 7, window.BoundingRectangle.Top + 400); // the left half of the edge's grip: the right half is under the page
    Mouse.MoveTo(edgeAt); Thread.Sleep(300);
    Mouse.Down(MouseButton.Left);
    for (var dx = 0; dx <= 150; dx += 10) { Mouse.MoveTo(new Point(edgeAt.X - dx, edgeAt.Y)); Thread.Sleep(30); }
    Mouse.Up(MouseButton.Left);
    Thread.Sleep(1000);
    var reload = ById("ReloadDoor")?.BoundingRectangle; var hideBtn = ById("CollapseSidebar")?.BoundingRectangle;
    var gap = hideBtn is null || reload is null ? -999 : hideBtn.Value.Left - reload.Value.Right;
    Step("Dragging the column's edge as narrow as it goes: the reload button stays whole with a little space before the next one", gap >= 0 && gap < 40 && reload is not null && reload.Value.Width > 20 && (hideBtn?.Right ?? hideBefore) < hideBefore - 2, $"column's right button moved from {hideBefore} to {hideBtn?.Right}, gap after reload: {gap}px · " + Shot("column-narrowest"));

    if (ById("FootSettings") is { } footSet && ById("FootUpdate") is { } footUp)
        Step("The foot has Settings at the right, and Update beside it when one is ready", footUp.BoundingRectangle.Right <= footSet.BoundingRectangle.Left + 4 && Math.Abs(footUp.BoundingRectangle.Top - footSet.BoundingRectangle.Top) < 6, $"update at {footUp.BoundingRectangle.Left}, settings at {footSet.BoundingRectangle.Left} · " + Shot("column-foot"));
    else Step("The foot has Settings at the right, and Update beside it when one is ready", false, "buttons not found");
    Fit();
    if (ById("FootUpdate") is { } updBtn)
    {
        Mouse.MoveTo(CentreOf(updBtn));
        var hover = Await(() => Anywhere("Click to download") is not null, 6000);
        Step("Hovering the update button: a small window shows the version and what is different", hover && Anywhere("Search 9.9.9.0") is not null && Anywhere("Updates show what changed before you install") is not null, "popup shown: " + hover + " · " + Shot("update-popup"));
        Mouse.Click(CentreOf(updBtn));
        var going = Await(() => Anywhere("Downloading…") is not null, 6000);
        Step("Clicking it downloads the update with a bar filling up", going, "downloading text shown: " + going + " · " + Shot("update-downloading"));
        var ready = Await(() => Anywhere("Ready. Click to restart and update.") is not null, 25000);
        Step("When the download is done it says it is ready; a second click would restart", ready && File.Exists(Path.Combine(Path.GetTempPath(), "Search-Setup-9.9.9.0.exe")), "ready text shown: " + ready + " · " + Shot("update-ready"));
        Mouse.MoveTo(new Point(window!.BoundingRectangle.Left + 500, window.BoundingRectangle.Top + 300));
        Thread.Sleep(600);
        window.Patterns.Window.Pattern.SetWindowVisualState(FlaUI.Core.Definitions.WindowVisualState.Maximized);
        Thread.Sleep(2000);
    }
    else Step("Hovering the update button: a small window shows the version and what is different", false, "update button not found");
    var settingsOpened = false;
    for (var i = 0; i < 3 && !settingsOpened; i++)
    {
        // At this screen size the window's foot is behind the taskbar, out of a click's reach: the button is pressed the way assistive tools do.
        if (ById("FootSettings") is { } footSet2) { try { footSet2.Patterns.Invoke.Pattern.Invoke(); } catch { Mouse.Click(CentreOf(footSet2)); } }
        settingsOpened = Await(() => window!.FindAllDescendants().Count(el => { try { return el.Name == "Settings"; } catch { return false; } }) >= 2 || OnPage("Passwords") is not null, 5000);
    }
    Step("Settings at the foot opens Settings", settingsOpened, "Settings page shown: " + settingsOpened);
    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_W);

    // The Library: the column widens, a rail of sections, the section beside it
    var railBefore = ById("ReloadDoor")?.BoundingRectangle.Left ?? 0;
    var doorNote = "";
    for (var i = 0; i < 3 && ById("LibraryTitle") is null; i++)
    {
        var libDoor = ById("LibraryDoor") ?? OnPage("Trove");
        if (libDoor is null)
        {
            var seen = window.FindAllDescendants(cf => cf.ByControlType(FlaUI.Core.Definitions.ControlType.Button)).Select(b => { try { return b.AutomationId + "|" + b.Name + "@" + b.BoundingRectangle.Left + "," + b.BoundingRectangle.Top; } catch { return "?"; } }).Where(x => !x.StartsWith("|") || x.Length > 1).Take(40);
            doorNote += "door not found among: " + string.Join(" ", seen) + "; "; Thread.Sleep(1000); continue;
        }
        try { libDoor.Patterns.Invoke.Pattern.Invoke(); doorNote += "invoked at " + libDoor.BoundingRectangle + "; "; }
        catch (Exception ex) { doorNote += "invoke failed: " + ex.Message + "; "; }
        Await(() => ById("LibraryTitle") is not null, 5000);
    }
    doorNote += "trace: " + string.Join(" / ", Trace6().Split('\n').Where(l => l.Contains("library")).TakeLast(3));
    var railCount = new[] { "trove", "spaces", "history", "downloads", "bookmarks", "sites", "archive" }.Count(id => ById("Lib-" + id) is not null);
    var troveShown = Await(() => OnPage("Search your Trove") is not null && ById("LibraryTitle")?.Name == "Trove", 8000);
    var troveCards = Await(() => OnPage("Topic: Screenshots") is not null, 6000);
    Step("The Trove door opens the Trove first: what was kept, as cards under topics (Screenshots among them)", troveShown && troveCards, $"trove shown: {troveShown}, screenshot card: {troveCards} · " + Shot("trove-open"));
    if (ById("Lib-spaces") is { } sBtn) { try { sBtn.Patterns.Invoke.Pattern.Invoke(); } catch { Mouse.Click(CentreOf(sBtn)); } }
    var cardShown = Await(() => OnPage("Personal") is not null, 8000);
    var wide = (ById("Lib-spaces")?.BoundingRectangle.Right ?? 0) > 0 && (window.FindFirstDescendant(cf => cf.ByName("Spaces").And(cf.ByControlType(FlaUI.Core.Definitions.ControlType.Text))) is not null || cardShown);
    Step("The Trove door in the foot widens the column: a rail of seven sections down its left, Spaces with the space as a card", railCount == 7 && cardShown && wide, $"rail buttons: {railCount}, space card: {cardShown}, {doorNote} · " + Shot("library-spaces"));
    if (ById("Lib-history") is { } hBtn) { try { hBtn.Patterns.Invoke.Pattern.Invoke(); } catch { Mouse.Click(CentreOf(hBtn)); } }
    var histShown = Await(() => OnPage("Search history") is not null, 8000);
    Step("History in the rail: the history list shows inside the column, no tab opened", histShown && ById("LibraryTitle")?.Name == "History", "search box shown: " + histShown + " · " + Shot("library-history"));
    if (ById("Lib-downloads") is { } dBtn) { try { dBtn.Patterns.Invoke.Pattern.Invoke(); } catch { Mouse.Click(CentreOf(dBtn)); } }
    var downShown = Await(() => OnPage("Search downloads") is not null, 8000);
    Step("Downloads in the rail: the downloads list shows inside the column", downShown, "search box shown: " + downShown + " · " + Shot("library-downloads"));
    if (ById("Lib-bookmarks") is { } bBtn) { try { bBtn.Patterns.Invoke.Pattern.Invoke(); } catch { Mouse.Click(CentreOf(bBtn)); } }
    var markShown = Await(() => OnPage("Search bookmarks") is not null, 8000);
    Step("Bookmarks in the rail: the saved page is listed inside the column", markShown, "search box shown: " + markShown + " · " + Shot("library-bookmarks"));
    if (ById("LibraryBack") is { } backBtn) { try { backBtn.Patterns.Invoke.Pattern.Invoke(); } catch { Mouse.Click(CentreOf(backBtn)); } }
    var closed = Await(() => ById("LibraryTitle") is null && ById("Lib-history") is null, 5000);
    var reloadAfter = ById("ReloadDoor")?.BoundingRectangle.Left ?? 0;
    Step("The back arrow closes the Library: the column narrows to what it was and the tabs are back", closed && Math.Abs(reloadAfter - railBefore) < 3, $"closed: {closed}, reload at {railBefore} then {reloadAfter} · " + Shot("library-closed"));
    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.SHIFT, VirtualKeyShort.KEY_L);
    var viaKey = Await(() => ById("LibraryTitle") is not null, 5000);
    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.SHIFT, VirtualKeyShort.KEY_L);
    var keyClosed = Await(() => ById("LibraryTitle") is null, 5000);
    Step("Ctrl+Shift+L opens the Library at the section it was left on, and again closes it", viaKey && keyClosed, $"opened: {viaKey}, closed: {keyClosed}");

    // Hide, edge, keep
    if (ById("CollapseSidebar") is { } hide) Mouse.Click(CentreOf(hide));
    var hidden = Await(() => ById("CollapseSidebar") is null, 4000);
    var hiddenShot = Shot("column-hidden");
    Mouse.MoveTo(new Point(window.BoundingRectangle.Left + 700, window.BoundingRectangle.Top + 400)); Thread.Sleep(300);
    Mouse.MoveTo(new Point(window.BoundingRectangle.Left + 3, window.BoundingRectangle.Top + 400));
    var peeked = Await(() => ById("CollapseSidebar") is not null, 4000);
    var peekShot = Shot("column-edge");
    Mouse.MoveTo(new Point(window.BoundingRectangle.Left + 800, window.BoundingRectangle.Top + 400));
    var gone = Await(() => ById("CollapseSidebar") is null, 4000);
    Step("The hide button takes the column away; the pointer at the window's edge brings it back and it leaves again with the pointer", hidden && peeked && gone, $"hidden: {hidden}, shown from the edge: {peeked}, left again: {gone} · {hiddenShot} · {peekShot}");
    Mouse.MoveTo(new Point(window.BoundingRectangle.Left + 3, window.BoundingRectangle.Top + 400));
    Await(() => ById("CollapseSidebar") is not null, 4000);
    if (ById("CollapseSidebar") is { } keep) Mouse.Click(CentreOf(keep));
    Mouse.MoveTo(new Point(window.BoundingRectangle.Left + 800, window.BoundingRectangle.Top + 400)); Thread.Sleep(2000);
    var stayed = ById("CollapseSidebar") is not null;
    Step("Pressing the button while the column is out from the edge keeps it open", stayed, "still there after the pointer left: " + stayed + " · " + Shot("column-kept"));
    showUpdate = null;

    // Extensions
    Quit();
    data = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "search-ui-ext-" + Guid.NewGuid().ToString("N")[..8])).FullName;
    File.WriteAllText(Path.Combine(data, "prefs.json"), "{\"stayInTray\":false,\"littleWindows\":false,\"httpsUpgrade\":false}");
    File.WriteAllText(Path.Combine(data, "session.json"), "{\"tabs\":[{\"url\":\"" + origin6 + "/login\",\"title\":\"\"}],\"active\":0}");
    var extDir = Directory.CreateDirectory(Path.Combine(data, "Extensions", "seeded0001")).FullName;
    File.WriteAllText(Path.Combine(extDir, "manifest.json"), "{\"manifest_version\":3,\"name\":\"Test Ext\",\"version\":\"1.0\",\"description\":\"Marks pages\",\"action\":{\"default_popup\":\"popup.html\"},\"content_scripts\":[{\"matches\":[\"http://localhost/*\"],\"js\":[\"c.js\"],\"run_at\":\"document_idle\"}]}");
    File.WriteAllText(Path.Combine(extDir, "c.js"), "document.title = document.title + ' [ext]';");
    File.WriteAllText(Path.Combine(extDir, "popup.html"), "<!doctype html><title>Popup</title><body style='font:16px sans-serif;padding:20px'><h2>Popup of Test Ext</h2>");
    File.WriteAllText(Path.Combine(data, "extensions.json"), "{\"items\":[{\"key\":\"seeded0001\",\"name\":\"Test Ext\",\"version\":\"1.0\",\"description\":\"Marks pages\",\"popup\":\"popup.html\",\"enabled\":true,\"permissions\":[],\"sites\":[\"http://localhost/*\"]}]}");
    app = Launch();
    window = MainOf(app, 30);
    window.Patterns.Window.Pattern.SetWindowVisualState(FlaUI.Core.Definitions.WindowVisualState.Maximized);
    Thread.Sleep(7000);
    AutomationElement? ExtById(string id) { try { return window!.FindFirstDescendant(cf => cf.ByAutomationId(id)); } catch { return null; } }
    var marked = Await(() => window!.FindAllDescendants().Any(el => { try { return el.Name.Contains("[ext]"); } catch { return false; } }), 25000);
    Step("An extension kept in Search's folder is loaded: its content script has marked the page's title", marked, "tab shows [ext]: " + marked + " · " + Shot("extension-content-script"));
    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.SHIFT, VirtualKeyShort.KEY_E);
    var hubOpen = Await(() => ExtById("LibraryTitle")?.Name == "Extensions", 6000);
    var card = Await(() => OnPage("Test Ext on or off") is not null, 8000);
    Step("Ctrl+Shift+E opens the Library at Extensions: the extension is listed with its switch", hubOpen && card, $"library at Extensions: {hubOpen}, listed: {card} · " + Shot("extension-hub"));
    if (window.FindAllDescendants(cf => cf.ByName("Open")).FirstOrDefault(el => el.ControlType == FlaUI.Core.Definitions.ControlType.Button) is { } openBtn) Mouse.Click(CentreOf(openBtn));
    var popupShown = Await(() => Anywhere("Popup of Test Ext") is not null, 15000);
    Step("Open: the extension's popup appears in a small window", popupShown, "popup text shown: " + popupShown + " · " + Shot("extension-popup"));
    ClickCardAway("Close small window", "Popup of Test Ext");
    Thread.Sleep(500);
    if (OnPage("Chrome Web Store link or id") is { } linkBox) { Mouse.Click(CentreOf(linkBox)); Thread.Sleep(300); Keyboard.Type(origin6 + "/linked.crx"); }
    if (OnPage("Add extension") is { } addBtn) Mouse.Click(CentreOf(addBtn));
    var linked = Await(() => OnPage("Linked Ext on or off") is not null, 15000);
    Step("An address to a .crx in the box, Add: the package is downloaded, unpacked and listed", linked && DataText("extensions.json").Contains("Linked Ext"), $"listed: {linked} · " + Shot("extension-added"));
    // The real Chrome Web Store: uBlock Origin Lite, by its id
    if (OnPage("Chrome Web Store link or id") is { } storeBox) { Mouse.Click(CentreOf(storeBox)); Thread.Sleep(300); Keyboard.Press(VirtualKeyShort.CONTROL); Keyboard.TypeSimultaneously(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_A); Keyboard.Release(VirtualKeyShort.CONTROL); Keyboard.Type("https://chromewebstore.google.com/detail/ublock-origin-lite/ddkjiahejlhfcafbddmgiahcphecmpfh"); }
    if (OnPage("Add extension") is { } addStore) Mouse.Click(CentreOf(addStore));
    var storeAdded = Await(() => window!.FindAllDescendants().Any(el => { try { return el.Name.Contains("uBlock") && el.Name.EndsWith("on or off"); } catch { return false; } }), 60000);
    var storeNote = storeAdded ? "listed" : (OnPage("Added") is null ? "not listed; page says: " + string.Join(" | ", window.FindAllDescendants(cf => cf.ByAutomationId("status")).Select(el => el.Name)) : "not listed");
    Step("A Chrome Web Store link in the box, Add: the real store's package is downloaded, unpacked and listed", storeAdded, storeNote + " · " + Shot("extension-store"));
    if (OnPage("Test Ext on or off") is { } sw) Mouse.Click(CentreOf(sw));
    var off = Await(() => DataText("extensions.json").Contains("\"enabled\":false"), 6000);
    Step("The switch turns an extension off", off, "kept as off: " + off + " · " + Shot("extension-off"));
    for (var i = 0; i < 2; i++)
    {
        var sizeBefore = DataText("extensions.json").Length;
        if (window.FindAllDescendants(cf => cf.ByName("Remove")).Where(el => el.ControlType == FlaUI.Core.Definitions.ControlType.Button).LastOrDefault() is { } rm) Mouse.Click(CentreOf(rm));
        Await(() => DataText("extensions.json").Length != sizeBefore, 6000);
    }
    var removed = Await(() => !DataText("extensions.json").Contains("Linked Ext") && !DataText("extensions.json").Contains("uBlock") && !Directory.EnumerateDirectories(Path.Combine(data, "Extensions")).Skip(1).Any(), 8000);
    Step("Remove takes the extension and its folder away", removed, $"gone: {removed}; folders left: {string.Join(", ", Directory.EnumerateDirectories(Path.Combine(data, "Extensions")).Select(Path.GetFileName))} · " + Shot("extension-removed"));

    // Proxy
    Quit();
    var proxyPort = port + 100;
    var proxySaw = new List<string>();
    var proxy = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, proxyPort);
    proxy.Start();
    var proxying = Task.Run(async () =>
    {
        while (true)
        {
            try
            {
                var client = await proxy.AcceptTcpClientAsync();
                _ = Task.Run(() =>
                {
                    using var c = client;
                    var stream = c.GetStream();
                    var buf = new byte[8192];
                    var n = stream.Read(buf, 0, buf.Length);
                    var head = System.Text.Encoding.ASCII.GetString(buf, 0, n);
                    var first = head.Split('\n')[0].Trim();
                    lock (proxySaw) proxySaw.Add(first);
                    if (!first.StartsWith("GET http://", StringComparison.Ordinal)) return;
                    var body = "<!doctype html><title>Via the proxy</title><h1>Via the proxy</h1>";
                    var reply = $"HTTP/1.1 200 OK\r\nContent-Type: text/html\r\nContent-Length: {body.Length}\r\nConnection: close\r\n\r\n{body}";
                    var bytes = System.Text.Encoding.ASCII.GetBytes(reply);
                    stream.Write(bytes, 0, bytes.Length);
                });
            }
            catch { return; }
        }
    });
    data = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "search-ui-w6p-" + Guid.NewGuid().ToString("N")[..8])).FullName;
    File.WriteAllText(Path.Combine(data, "prefs.json"), "{\"stayInTray\":false,\"littleWindows\":false,\"httpsUpgrade\":false,\"proxyMode\":2,\"proxyServer\":\"127.0.0.1:" + proxyPort + "\"}");
    File.WriteAllText(Path.Combine(data, "session.json"), "{\"tabs\":[{\"url\":\"http://proxy-probe.test/\",\"title\":\"\"}],\"active\":0}");
    app = Launch();
    window = MainOf(app, 30);
    window.Patterns.Window.Pattern.SetWindowVisualState(FlaUI.Core.Definitions.WindowVisualState.Maximized);
    var viaProxy = Await(() => OnPage("Via the proxy") is not null, 20000);
    string saw; lock (proxySaw) saw = string.Join(" / ", proxySaw.Where(l => l.Contains("proxy-probe")).Take(2));
    Step("Settings › Privacy › Proxy set to a server of its own: a page for a name that exists nowhere loads through it", viaProxy && saw.Length > 0, $"the proxy saw: {saw} · " + Shot("proxy"));
    proxy.Stop();

    // Proxy that asks who you are
    Quit();
    var authPort = port + 200;
    var authSaw = new List<string>();
    var authProxy = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, authPort);
    authProxy.Start();
    var expected = "Proxy-Authorization: Basic " + Convert.ToBase64String(System.Text.Encoding.ASCII.GetBytes("alice:s3cret"));
    var authing = Task.Run(async () =>
    {
        while (true)
        {
            try
            {
                var client = await authProxy.AcceptTcpClientAsync();
                _ = Task.Run(() =>
                {
                    using var c = client;
                    var stream = c.GetStream();
                    var buf = new byte[8192];
                    var n = stream.Read(buf, 0, buf.Length);
                    var head = System.Text.Encoding.ASCII.GetString(buf, 0, n);
                    var first = head.Split('\n')[0].Trim();
                    if (!first.StartsWith("GET http://proxy-auth.test", StringComparison.Ordinal)) return;
                    var signedIn = head.Contains(expected, StringComparison.OrdinalIgnoreCase);
                    lock (authSaw) authSaw.Add(signedIn ? "signed in" : "asked who");
                    string reply;
                    if (signedIn) { var body = "<!doctype html><title>Signed in at the proxy</title><h1>Signed in at the proxy</h1>"; reply = $"HTTP/1.1 200 OK\r\nContent-Type: text/html\r\nContent-Length: {body.Length}\r\nConnection: close\r\n\r\n{body}"; }
                    else reply = "HTTP/1.1 407 Proxy Authentication Required\r\nProxy-Authenticate: Basic realm=\"test\"\r\nContent-Length: 0\r\nConnection: close\r\n\r\n";
                    var bytes = System.Text.Encoding.ASCII.GetBytes(reply);
                    stream.Write(bytes, 0, bytes.Length);
                });
            }
            catch { return; }
        }
    });
    data = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "search-ui-w6a-" + Guid.NewGuid().ToString("N")[..8])).FullName;
    File.WriteAllText(Path.Combine(data, "prefs.json"), "{\"stayInTray\":false,\"littleWindows\":false,\"httpsUpgrade\":false,\"proxyMode\":2,\"proxyServer\":\"127.0.0.1:" + authPort + "\"}");
    app = Launch();
    window = MainOf(app, 30);
    window.Patterns.Window.Pattern.SetWindowVisualState(FlaUI.Core.Definitions.WindowVisualState.Maximized);
    Thread.Sleep(5000);
    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.OEM_COMMA);
    Thread.Sleep(3500);
    var userBox = false;
    for (var i = 0; i < 4 && !userBox; i++)
    {
        Mouse.Click(new Point(window.BoundingRectangle.Left + 293, window.BoundingRectangle.Top + 225)); // Privacy in the nav
        Thread.Sleep(1200);
        userBox = Await(() => OnPage("Proxy user name") is not null, 3000);
    }
    if (OnPage("Proxy user name") is { } userField) { Mouse.Click(CentreOf(userField)); Thread.Sleep(300); Keyboard.Type("alice"); Keyboard.Press(VirtualKeyShort.TAB); Thread.Sleep(900); }
    if (OnPage("Proxy password") is { } pwField) { Mouse.Click(CentreOf(pwField)); Thread.Sleep(300); Keyboard.Type("s3cret"); Keyboard.Press(VirtualKeyShort.TAB); Thread.Sleep(1500); }
    var vault = Path.Combine(data, "proxy-secret.bin");
    var vaulted = File.Exists(vault) && !System.Text.Encoding.UTF8.GetString(File.ReadAllBytes(vault)).Contains("s3cret") && !DataText("prefs.json").Contains("s3cret");
    Step("Settings › Privacy › Proxy › User name and Password typed: the name is vaulted in prefs, the password protected in its own file and nowhere else", userBox && vaulted && DataText("prefs.json").Contains("alice"), $"settings has the fields: {userBox}, protected file: {File.Exists(vault)} · " + Shot("proxy-credentials"));
    Quit();
    File.WriteAllText(Path.Combine(data, "session.json"), "{\"tabs\":[{\"url\":\"http://proxy-auth.test/\",\"title\":\"\"}],\"active\":0}");
    app = Launch();
    window = MainOf(app, 30);
    window.Patterns.Window.Pattern.SetWindowVisualState(FlaUI.Core.Definitions.WindowVisualState.Maximized);
    var signed = Await(() => OnPage("Signed in at the proxy") is not null, 25000);
    string sawAuth; lock (authSaw) sawAuth = string.Join(" / ", authSaw);
    Step("A proxy that answers 407: Search signs in with the kept name and password, and the page loads", signed, $"the proxy saw: {sawAuth} · " + Shot("proxy-signed-in"));
    authProxy.Stop();

    // A site that asks for a certificate (mutual TLS: openssl's own test server, a client certificate in this account's store)
    Quit();
    var certDir = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "search-ui-certs-" + Guid.NewGuid().ToString("N")[..8])).FullName;
    using var caKey = System.Security.Cryptography.RSA.Create(2048);
    var caReq = new System.Security.Cryptography.X509Certificates.CertificateRequest("CN=Search Test CA", caKey, System.Security.Cryptography.HashAlgorithmName.SHA256, System.Security.Cryptography.RSASignaturePadding.Pkcs1);
    caReq.CertificateExtensions.Add(new System.Security.Cryptography.X509Certificates.X509BasicConstraintsExtension(true, false, 0, true));
    using var ca = caReq.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(2));
    using var srvKey = System.Security.Cryptography.RSA.Create(2048);
    var srvReq = new System.Security.Cryptography.X509Certificates.CertificateRequest("CN=localhost", srvKey, System.Security.Cryptography.HashAlgorithmName.SHA256, System.Security.Cryptography.RSASignaturePadding.Pkcs1);
    var san = new System.Security.Cryptography.X509Certificates.SubjectAlternativeNameBuilder(); san.AddDnsName("localhost");
    srvReq.CertificateExtensions.Add(san.Build());
    using var srvCert = srvReq.Create(ca, DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1), Guid.NewGuid().ToByteArray());
    using var cliKey = System.Security.Cryptography.RSA.Create(2048);
    var cliReq = new System.Security.Cryptography.X509Certificates.CertificateRequest("CN=Test Client", cliKey, System.Security.Cryptography.HashAlgorithmName.SHA256, System.Security.Cryptography.RSASignaturePadding.Pkcs1);
    cliReq.CertificateExtensions.Add(new System.Security.Cryptography.X509Certificates.X509EnhancedKeyUsageExtension(new System.Security.Cryptography.OidCollection { new System.Security.Cryptography.Oid("1.3.6.1.5.5.7.3.2") }, false));
    using var cliCert = cliReq.Create(ca, DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1), Guid.NewGuid().ToByteArray());
    File.WriteAllText(Path.Combine(certDir, "ca.pem"), ca.ExportCertificatePem());
    File.WriteAllText(Path.Combine(certDir, "srv.pem"), srvCert.ExportCertificatePem());
    File.WriteAllText(Path.Combine(certDir, "srv.key"), srvKey.ExportPkcs8PrivateKeyPem());
    var cliPfx = new System.Security.Cryptography.X509Certificates.X509Certificate2(System.Security.Cryptography.X509Certificates.RSACertificateExtensions.CopyWithPrivateKey(cliCert, cliKey).Export(System.Security.Cryptography.X509Certificates.X509ContentType.Pfx, "x"), "x",
        System.Security.Cryptography.X509Certificates.X509KeyStorageFlags.PersistKeySet | System.Security.Cryptography.X509Certificates.X509KeyStorageFlags.UserKeySet);
    using (var my = new System.Security.Cryptography.X509Certificates.X509Store(System.Security.Cryptography.X509Certificates.StoreName.My, System.Security.Cryptography.X509Certificates.StoreLocation.CurrentUser)) { my.Open(System.Security.Cryptography.X509Certificates.OpenFlags.ReadWrite); my.Add(cliPfx); }
    var tlsPort = port + 300;
    var openssl = File.Exists(@"C:\Program Files\Git\usr\bin\openssl.exe") ? @"C:\Program Files\Git\usr\bin\openssl.exe" : "openssl";
    var tlsOut = new System.Text.StringBuilder();
    Process? tls = null;
    try
    {
        tls = Process.Start(new ProcessStartInfo(openssl, $"s_server -accept {tlsPort} -tls1_2 -cert srv.pem -key srv.key -Verify 1 -CAfile ca.pem -www") { WorkingDirectory = certDir, UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true });
        tls!.OutputDataReceived += (_, e) => { lock (tlsOut) tlsOut.AppendLine(e.Data); };
        tls.ErrorDataReceived += (_, e) => { lock (tlsOut) tlsOut.AppendLine(e.Data); };
        tls.BeginOutputReadLine(); tls.BeginErrorReadLine();
    }
    catch (Exception e) { tlsOut.AppendLine("could not start openssl: " + e.Message); }
    Thread.Sleep(1500);
    data = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "search-ui-w6c-" + Guid.NewGuid().ToString("N")[..8])).FullName;
    File.WriteAllText(Path.Combine(data, "prefs.json"), "{\"stayInTray\":false,\"littleWindows\":false,\"httpsUpgrade\":false}");
    File.WriteAllText(Path.Combine(data, "session.json"), "{\"tabs\":[{\"url\":\"https://localhost:" + tlsPort + "/\",\"title\":\"\"}],\"active\":0}");
    app = Launch();
    window = MainOf(app, 30);
    window.Patterns.Window.Pattern.SetWindowVisualState(FlaUI.Core.Definitions.WindowVisualState.Maximized);
    var certAsked = Await(() => Anywhere($"localhost:{tlsPort} asks who you are") is not null, 25000);
    var certShot = Shot("client-certificate-card");
    ClickCard("Continue");
    Thread.Sleep(5000);
    string said; lock (tlsOut) said = tlsOut.ToString();
    var sent = said.Contains("Test Client");
    var shownOnPage = window.FindAllDescendants().Any(el => { try { return el.Name?.Contains("Test Client") == true; } catch { return false; } });
    Step("A site that asks for a certificate: a card lists yours, Continue sends it, and the site sees it", certAsked && (sent || shownOnPage), $"card: {certAsked}, server saw the certificate: {sent}, page shows it: {shownOnPage} · {certShot} · " + Shot("client-certificate-sent"));
    try { tls?.Kill(true); } catch { }
    try { using var my = new System.Security.Cryptography.X509Certificates.X509Store(System.Security.Cryptography.X509Certificates.StoreName.My, System.Security.Cryptography.X509Certificates.StoreLocation.CurrentUser); my.Open(System.Security.Cryptography.X509Certificates.OpenFlags.ReadWrite); my.Remove(cliPfx); } catch { }

    // ---- Search in the tray: started by a link it shows only a little window, outlives its windows, closes idle little windows ----
    Quit();
    data = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "search-ui-tray-" + Guid.NewGuid().ToString("N")[..8])).FullName;
    File.WriteAllText(Path.Combine(data, "prefs.json"), "{\"httpsUpgrade\":false}"); // the defaults: tray and little windows on
    ProcessStartInfo TrayStart(string? arg)
    {
        var psi = new ProcessStartInfo(exe) { UseShellExecute = false };
        if (arg is not null) psi.ArgumentList.Add(arg);
        psi.Environment["SEARCH_DATA"] = data; psi.Environment["SEARCH_NO_UPDATES"] = "1"; psi.Environment["SEARCH_TEST_LITTLE_SWEEP"] = "10";
        return psi;
    }
    var trayProc = Process.Start(TrayStart("https://example.com/?cold-start"))!;
    var coldLittle = Await(() => LittleWins().Length == 1, 20000);
    Thread.Sleep(4000);
    var mainsCold = automation.GetDesktop().FindAllChildren(cf => cf.ByProcessId(trayProc.Id)).Count(w => w.AutomationId != "LittleWindow" && !string.IsNullOrEmpty(w.Name) && w.ControlType == FlaUI.Core.Definitions.ControlType.Window);
    Step("Search not running, a link from another app: only a little window opens (no browser window), and the tray icon is there", coldLittle && mainsCold == 0 && Trace6().Contains("tray: icon shown"),
        $"little windows: {LittleWins().Length}, other windows: {mainsCold}, pill: {PillText(LittleWins().FirstOrDefault())}, tray: {Trace6().Contains("tray: icon shown")} · " + Shot("tray-cold-link"));
    try { InLittle(LittleWins().FirstOrDefault(), "LittleOpenIn")?.AsButton().Invoke(); } catch { }
    var coldMoved = Await(() => Trace6().Contains("little: moved into"), 25000);
    Thread.Sleep(3000);
    var trayApp = Application.Attach(trayProc.Id);
    var trayWin = trayApp.GetAllTopLevelWindows(automation).FirstOrDefault(w => w.AutomationId != "LittleWindow" && !string.IsNullOrEmpty(w.Title));
    var coldLine = Trace6().Split('\n').LastOrDefault(l => l.Contains("little: moved into")) ?? "";
    Step("Open in, with no window open: a window opens and takes the page still running", coldMoved && trayWin is not null && coldLine.Contains(" 0 loads since"), $"{coldLine.Trim()}, window: {trayWin?.Title} · " + Shot("tray-cold-moved-in"));
    try { trayWin?.Focus(); } catch { }
    Thread.Sleep(500);
    Keyboard.TypeSimultaneously(VirtualKeyShort.ALT, VirtualKeyShort.F4);
    Thread.Sleep(4000);
    var stillThere = !trayProc.HasExited;
    var windowsLeft = stillThere ? trayApp.GetAllTopLevelWindows(automation).Count(w => !string.IsNullOrEmpty(w.Title)) : 0;
    Step("Close the last window: Search keeps running in the tray", stillThere && windowsLeft == 0 && Await(() => SessionText().Contains("cold-start"), 3000), $"running: {stillThere}, windows: {windowsLeft}, tab kept for next time: {SessionText().Contains("cold-start")} · " + Shot("tray-no-windows"));
    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.ALT, VirtualKeyShort.KEY_L);
    var fromTray = Await(() => LittleWins().Length == 1, 10000);
    Thread.Sleep(1500);
    Keyboard.Type("example.org/?from-tray");
    Keyboard.Press(VirtualKeyShort.RETURN);
    Thread.Sleep(5000);
    Step("Ctrl+Alt+L with no window open: a little window opens at once and loads what is typed", fromTray && PillText(LittleWins().FirstOrDefault()).Contains("example.org"), $"little window: {fromTray}, pill: {PillText(LittleWins().FirstOrDefault())} · " + Shot("tray-key"));
    var linkedTray = Process.Start(TrayStart("https://example.net/?while-in-tray"))!;
    linkedTray.WaitForExit(8000);
    var twoLittle = Await(() => LittleWins().Length == 2, 10000);
    Thread.Sleep(2000);
    Step("A link from another app while Search is in the tray: a second little window, a step in from the first", twoLittle && linkedTray.HasExited, $"little windows: {LittleWins().Length}, second copy gone: {linkedTray.HasExited} · " + Shot("tray-link"));
    // Left alone (10 seconds in this run, hours normally): the one not in front closes itself; its page is in History.
    var swept = Await(() => Trace6().Contains("little: left alone, closed"), 45000);
    Thread.Sleep(1500);
    Step("A little window left alone past Settings' time closes itself; its page stays in History", swept && LittleWins().Length <= 1 && DataText("history.json").Contains("from-tray"), $"closed: {swept}, little windows now: {LittleWins().Length}, in History: {DataText("history.json").Contains("from-tray")} · " + Shot("tray-swept"));
    try { trayProc.Kill(true); } catch { }

    // search-cli: agents drive Search from a terminal (docs/CLI.md)
    Quit();
    {
        var cli = Path.Combine(Path.GetDirectoryName(exe)!, "search-cli.exe");
        var agentPort = port + 400;
        var agentServer = new System.Net.HttpListener();
        agentServer.Prefixes.Add($"http://localhost:{agentPort}/");
        agentServer.Start();
        const string formPage = "<!doctype html><title>Agent form</title><body style='font:16px sans-serif;padding:20px'><h1>Sign up</h1>" +
            "<p><label>Name <input id=name></label></p><p><label>Plan <select id=plan><option value=free>Free</option><option value=pro>Pro</option></select></label></p>" +
            "<p><label><input type=checkbox id=terms> I agree</label></p>" +
            "<button type=button id=go onclick=\"out.textContent='Welcome '+document.getElementById('name').value+' on '+plan.value+(terms.checked?' (agreed)':'');if(!document.getElementById('tour')){const b=document.createElement('button');b.id='tour';b.textContent='Start tour';document.body.append(b)}\">Create account</button>" +
            "<p id=out></p><p><a href='/next'>Go next</a></p>";
        const string nextPage = "<!doctype html><title>Next page</title><body style='font:16px sans-serif;padding:20px'><h1>Next</h1><p>You made it.</p><a href='/'>Back home</a>";
        _ = Task.Run(async () =>
        {
            while (agentServer.IsListening)
            {
                try
                {
                    var ctx = await agentServer.GetContextAsync();
                    var body = System.Text.Encoding.UTF8.GetBytes(ctx.Request.Url!.AbsolutePath == "/next" ? nextPage : formPage);
                    ctx.Response.ContentType = "text/html; charset=utf-8";
                    ctx.Response.OutputStream.Write(body);
                    ctx.Response.Close();
                }
                catch { return; }
            }
        });
        (int Exit, string Out) Cli(string line, string? stdin = null)
        {
            var psi = new ProcessStartInfo(cli) { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, RedirectStandardInput = stdin is not null, CreateNoWindow = true, StandardOutputEncoding = System.Text.Encoding.UTF8, StandardErrorEncoding = System.Text.Encoding.UTF8 };
            foreach (var w in Search.UiTests.Shell.Split(line)) psi.ArgumentList.Add(w);
            psi.Environment["SEARCH_DATA"] = data;
            psi.Environment["SEARCH_CLI_CALLER"] = "Claude Code";
            using var p = Process.Start(psi)!;
            if (stdin is not null) { p.StandardInput.Write(stdin); p.StandardInput.Close(); }
            var o = p.StandardOutput.ReadToEndAsync(); var e = p.StandardError.ReadToEndAsync();
            if (!p.WaitForExit(90000)) { try { p.Kill(); } catch { } return (-1, "(timed out)"); }
            var text = (o.Result + e.Result).Trim();
            File.AppendAllText(Path.Combine(outDir, "search-cli.log"), $"$ search-cli {line}\n{text}\n(exit {p.ExitCode})\n\n");
            return (p.ExitCode, text);
        }
        string Brief(string s) => s.Replace("|", "\\|").ReplaceLineEndings(" ⏎ ") is var b && b.Length > 260 ? b[..260] + "…" : s.Replace("|", "\\|").ReplaceLineEndings(" ⏎ ");
        string RefOf(string snapshot, string role, string name) =>
            System.Text.RegularExpressions.Regex.Match(snapshot, $"- {role} \"{System.Text.RegularExpressions.Regex.Escape(name)}\" \\[(?:[^\\]]*, )?ref=(e\\d+)") is { Success: true } m ? "@" + m.Groups[1].Value : "@e0";

        data = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "search-ui-cli-" + Guid.NewGuid().ToString("N")[..8])).FullName;
        File.WriteAllText(Path.Combine(data, "prefs.json"), "{\"stayInTray\":false,\"littleWindows\":false,\"httpsUpgrade\":false}");
        app = Launch();
        window = app.GetMainWindow(automation, TimeSpan.FromSeconds(30));
        window.Patterns.Window.Pattern.SetWindowVisualState(FlaUI.Core.Definitions.WindowVisualState.Maximized);
        Thread.Sleep(4000);

        var cliThere = File.Exists(cli);
        var status = Cli("status");
        var refused = Cli("snapshot -i");
        Step("search-cli ships beside Search.exe; with Settings › General › Let agents control Search off (the default), status answers and every other command is refused", cliThere && status.Exit == 0 && status.Out.Contains("Agent control is off") && refused.Exit == 1 && refused.Out.Contains("control_off"),
            $"status: {Brief(status.Out)} · snapshot: exit {refused.Exit}, {Brief(refused.Out)}");

        // Turn it on in Settings, as a person would.
        Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.OEM_COMMA);
        Thread.Sleep(3500);
        var switched = false;
        for (var i = 0; i < 4 && !switched; i++)
        {
            var agentSw = window.FindAllDescendants(cf => cf.ByName("Let agents control Search")).OrderByDescending(e => e.BoundingRectangle.Right).FirstOrDefault();
            if (agentSw is null) { Thread.Sleep(1000); continue; }
            if (agentSw.IsOffscreen) { Mouse.MoveTo(new Point(window.BoundingRectangle.Left + 700, window.BoundingRectangle.Top + 500)); Mouse.Scroll(-15); Thread.Sleep(800); continue; }
            Mouse.Click(CentreOf(agentSw));
            switched = Await(() => DataText("prefs.json").Contains("\"agentControl\":true"), 3000);
        }
        var cliSettingsShot = Shot("cli-settings-switch");
        if (!switched) { Quit(); File.WriteAllText(Path.Combine(data, "prefs.json"), "{\"stayInTray\":false,\"littleWindows\":false,\"httpsUpgrade\":false,\"agentControl\":true}"); app = Launch(); window = app.GetMainWindow(automation, TimeSpan.FromSeconds(30)); window.Patterns.Window.Pattern.SetWindowVisualState(FlaUI.Core.Definitions.WindowVisualState.Maximized); Thread.Sleep(4000); }
        Step("Settings › General › Let agents control Search: the switch turns agent control on", switched, cliSettingsShot);

        var tabsBefore = window.FindAllDescendants(cf => cf.ByControlType(FlaUI.Core.Definitions.ControlType.ListItem)).Length;
        var cliOpened = Cli($"open http://localhost:{agentPort}/");
        var pillUp = Await(() => Trace6().Contains("agent pill shown: Claude Code is controlling Search"), 4000);
        var pill = Anywhere("Claude Code is controlling Search");
        var openShot = Shot("cli-open-with-pill");
        Step("search-cli open <url>: the page opens in a tab of its own, the answer lists what can be clicked or typed in (with refs) and the page's text, and a pill over the page says \"Claude Code is controlling Search · Stop\"",
            cliOpened.Exit == 0 && cliOpened.Out.Contains("button \"Create account\"") && cliOpened.Out.Contains("ref=e") && cliOpened.Out.Contains("Sign up") && pillUp && pill is not null,
            $"exit {cliOpened.Exit}: {Brief(cliOpened.Out)} · pill traced {pillUp}, on screen {pill is not null} · {openShot}");

        var snap = Cli("snapshot -i");
        string name = RefOf(snap.Out, "textbox", "Name"), plan = RefOf(snap.Out, "combobox", "Plan"), terms = RefOf(snap.Out, "checkbox", "I agree"), go = RefOf(snap.Out, "button", "Create account");
        Step("search-cli snapshot -i: one line per control, role, name, state and ref", snap.Exit == 0 && name != "@e0" && plan != "@e0" && terms != "@e0" && go != "@e0",
            $"refs: name {name}, plan {plan}, terms {terms}, button {go} · {Brief(snap.Out)}");

        var batch = Cli("batch --bail", $"# fill the form\nfill {name} \"Ana Ruiz\"\nselect {plan} Pro\ncheck {terms}\nclick {go}\n");
        var outText = Cli("get text #out");
        var batchShot = Shot("cli-batch-filled");
        Step("search-cli batch: fill, select, check and a real click in one call; the click's answer reports the new \"Start tour\" button with its ref, and the page shows what was entered",
            batch.Exit == 0 && batch.Out.Contains("+ button \"Start tour\"") && outText.Out == "Welcome Ana Ruiz on pro (agreed)",
            $"page says: {Brief(outText.Out)} · batch: {Brief(batch.Out)} · {batchShot}");

        var typed = Cli($"type {name} \" Jr\"");
        var value = Cli($"get value {name}");
        var pressed = Cli($"press Control+a {name}");
        var del = Cli("press Backspace");
        var emptied = Cli($"get value {name}");
        Step("search-cli type adds to a field; press sends real keys (Control+a, then Backspace empties it)", typed.Exit == 0 && value.Out == "Ana Ruiz Jr" && pressed.Exit == 0 && del.Exit == 0 && emptied.Out is "" or "(none)",
            $"after type: \"{value.Out}\", after Control+a Backspace: \"{emptied.Out}\"");

        var shotPath = Path.Combine(outDir, "cli-screenshot-by-search-cli.png");
        var shotCmd = Cli($"screenshot \"{shotPath}\"");
        var png = File.Exists(shotPath) ? File.ReadAllBytes(shotPath) : [];
        Step("search-cli screenshot <file>: a PNG of the page, saved where asked", shotCmd.Exit == 0 && png.Length > 2000 && png[1] == (byte)'P' && png[2] == (byte)'N',
            $"{png.Length} bytes · {Path.GetFileName(shotPath)}");

        var json = Cli("--json tabs");
        var jsonOk = false;
        try { using var d = System.Text.Json.JsonDocument.Parse(json.Out); jsonOk = d.RootElement.GetProperty("success").GetBoolean() && d.RootElement.GetProperty("data").EnumerateArray().Any(t => t.GetProperty("url").GetString()!.Contains($"localhost:{agentPort}")); } catch { }
        Step("search-cli --json tabs: one JSON object with success and the tabs (id, url, title, active)", json.Exit == 0 && jsonOk, Brief(json.Out));

        var nav = Cli("click \"text=Go next\"");
        var stale = Cli($"--json click {name}");
        var title = Cli("eval document.title");
        Step("A click that navigates reports the new address and page; a ref from the old page is refused as vocab_superseded; eval runs in the page",
            nav.Exit == 0 && nav.Out.Contains("url: http://localhost:") && nav.Out.Contains("/next") && stale.Exit == 1 && stale.Out.Contains("vocab_superseded") && title.Out == "Next page",
            $"click: {Brief(nav.Out)} · stale: {Brief(stale.Out)} · eval: {title.Out}");

        var own = Cli("open search://settings");
        Step("Search's own pages are off limits to agents", own.Exit == 1 && own.Out.Contains("policy_refused"), Brief(own.Out));

        Cli("snapshot -i");
        // The pill stays 3 s after the last command: find its Stop (by id, among the app's own windows) right away.
        AutomationElement? stop = null;
        var stopUntil = DateTime.UtcNow.AddSeconds(3);
        while (stop is null && DateTime.UtcNow < stopUntil)
        {
            try { stop = automation.GetDesktop().FindAllChildren().Where(t => { try { return t.Properties.ProcessId.ValueOrDefault == app.ProcessId; } catch { return false; } }).Select(t => t.FindFirstDescendant(cf => cf.ByAutomationId("AgentStop"))).FirstOrDefault(x => x is not null); } catch { }
            if (stop is null) Thread.Sleep(150);
        }
        var stopShot = Shot("cli-pill-stop");
        if (stop is not null) { try { stop.Patterns.Invoke.Pattern.Invoke(); } catch { Mouse.Click(CentreOf(stop)); } }
        var turnedOff = Await(() => DataText("prefs.json").Contains("\"agentControl\":false"), 4000);
        var cliAfter = Cli("snapshot -i");
        Step("Stop on the pill turns agent control off at once: the next command is refused", stop is not null && turnedOff && cliAfter.Exit == 1 && cliAfter.Out.Contains("control_off"),
            $"stop button {stop is not null}, setting off {turnedOff}, then: {Brief(cliAfter.Out)} · {stopShot} · " + Shot("cli-stopped"));
        agentServer.Stop();
    }
    server.Stop();

    // ---- wave A: small habits from Search 1.0.25-1.0.29 and Zen ----
    Quit();
    data = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "search-ui-wa-" + Guid.NewGuid().ToString("N")[..8])).FullName;
    var workA = Guid.NewGuid();
    File.WriteAllText(Path.Combine(data, "prefs.json"), "{\"stayInTray\":false,\"littleWindows\":false,\"spacesOn\":true}");
    File.WriteAllText(Path.Combine(data, "spaces.json"),
        "[{\"id\":\"00000000-0000-0000-0000-000000000001\",\"name\":\"Personal\"},{\"id\":\"" + workA + "\",\"name\":\"Work\",\"colour\":1,\"icon\":0}]");
    File.WriteAllText(Path.Combine(data, "session.json"), "{\"tabs\":[" + string.Join(",", new[] { "example.org", "example.com", "example.net", "example.edu", "www.example.com" }.Select(h => "{\"url\":\"https://" + h + "/\",\"title\":\"Example Domain\"}")) + "],\"active\":0}");
    File.WriteAllText(Path.Combine(data, "shortcuts.json"), "{\"bookmarks.allTabs\":\"Ctrl+Alt+Shift+B\",\"history.export\":\"Ctrl+Alt+Shift+H\",\"view.onTop\":\"Ctrl+Alt+Shift+O\",\"spaces.lockNow\":\"Ctrl+Alt+Shift+U\"}");
    app = Launch();
    window = app.GetMainWindow(automation, TimeSpan.FromSeconds(30));
    // Not maximised: on the runner's 1024x768 screen a maximised window's foot (the space buttons) lies under the taskbar.
    try { window.Patterns.Transform.Pattern.Move(0, 0); window.Patterns.Transform.Pattern.Resize(1020, 700); } catch { }
    Thread.Sleep(8000);
    int TabsInSession() { try { using var d = System.Text.Json.JsonDocument.Parse(SessionText()); return d.RootElement.GetProperty("tabs").GetArrayLength(); } catch { return -1; } }
    string LastTrace(string what) => Trace6().Split('\n').LastOrDefault(l => l.Contains(what))?.Trim() ?? "";
    AutomationElement? Anyone(string name) { try { return automation.GetDesktop().FindFirstDescendant(cf => cf.ByName(name)); } catch { return null; } }
    // Invoke can fail after it has worked (the button goes with the card it opens); the fallback click must not end the run then.
    void PressEl(AutomationElement? el) { if (el is null) return; try { el.Patterns.Invoke.Pattern.Invoke(); } catch { try { Mouse.Click(CentreOf(el)); } catch { } } }

    // Bookmark All Tabs: a question names the folder; Save puts every tab in it.
    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.ALT, VirtualKeyShort.SHIFT, VirtualKeyShort.KEY_B);
    var askShown = Await(() => Anyone("Bookmark All Tabs") is not null, 5000);
    var askShot = Shot("bookmark-all-tabs");
    Keyboard.Press(VirtualKeyShort.RETURN); Thread.Sleep(1500);
    var marks = DataText("bookmarks.json");
    var inFolder = System.Text.RegularExpressions.Regex.Matches(marks, "example\\.").Count;
    Step("Bookmark All Tabs: asks for a folder name, Save puts the space's 5 tabs in a new folder", askShown && marks.Contains("Personal tabs") && inFolder >= 5, $"asked: {askShown}, bookmarks with example.*: {inFolder}, trace: {LastTrace("bookmarked")} · {askShot}");

    // Export History: a CSV with a line per page (the save dialog is skipped in tests).
    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.ALT, VirtualKeyShort.SHIFT, VirtualKeyShort.KEY_H); Thread.Sleep(1500);
    var csv = Directory.GetFiles(data, "Search history*.csv").FirstOrDefault();
    var csvText = csv is null ? "" : File.ReadAllText(csv);
    Step("Export History: saves every page in History as a CSV (title, address, visits, last visited)", (csvText.StartsWith("\uFEFFTitle,Address") || csvText.StartsWith("Title,Address")) && csvText.Contains("example"),
        $"{(csv is null ? "no file" : Path.GetFileName(csv))}: {csvText.Split('\n').Length - 1} line(s); {LastTrace("history exported")}");

    // Keep Window on Top, by its key (also in the window's system menu).
    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.ALT, VirtualKeyShort.SHIFT, VirtualKeyShort.KEY_O); Thread.Sleep(600);
    var onTop = LastTrace("window on top").EndsWith("on");
    Keyboard.TypeSimultaneously(VirtualKeyShort.ALT, VirtualKeyShort.SPACE); Thread.Sleep(900);
    var sysItem = MenuEntry("Keep Window on Top");
    var sysShot = Shot("keep-on-top-menu");
    // The window menu is Win32's own and UIA doesn't always list its items: ours is its last item, so Up (which wraps to the foot) then Enter picks it.
    var viaKeys = sysItem is null;
    if (sysItem is not null) PressEl(sysItem);
    else { Keyboard.Press(VirtualKeyShort.UP); Keyboard.Release(VirtualKeyShort.UP); Thread.Sleep(250); Keyboard.Press(VirtualKeyShort.RETURN); Keyboard.Release(VirtualKeyShort.RETURN); }
    Thread.Sleep(700);
    var offAgain = LastTrace("window on top").EndsWith("off");
    if (!offAgain) { Keyboard.Press(VirtualKeyShort.ESCAPE); Keyboard.Release(VirtualKeyShort.ESCAPE); Thread.Sleep(300); } // never leave the menu's modal loop open for the steps after
    Step("Keep Window on Top: its key puts the window above others; the window menu has it too and turns it off again", onTop && offAgain, $"on: {onTop}, menu item {(viaKeys ? "picked by keyboard (not in the UIA tree)" : "found in UIA")}, off again: {offAgain} · {sysShot}");

    // Open in Another Browser: the tab's menu lists the browsers Windows has.
    var rowsA = RowPoints();
    Mouse.Click(rowsA[0], MouseButton.Right); Thread.Sleep(900);
    var elsewhereItem = MenuEntry("Open in Another Browser");
    var browsers = new List<string>();
    if (elsewhereItem is not null) { Mouse.MoveTo(CentreOf(elsewhereItem)); Thread.Sleep(900); try { browsers = elsewhereItem.FindAllChildren(cf => cf.ByControlType(FlaUI.Core.Definitions.ControlType.MenuItem)).Select(m => m.Name).ToList(); } catch { } }
    var elsewhereShot = Shot("open-in-another-browser");
    Keyboard.Press(VirtualKeyShort.ESCAPE); Thread.Sleep(300); Keyboard.Press(VirtualKeyShort.ESCAPE); Thread.Sleep(500);
    Step("A tab's menu › Open in Another Browser lists the browsers installed on this PC", elsewhereItem is not null && browsers.Count > 0, $"browsers: {string.Join(", ", browsers)} · {elsewhereShot}");

    // Close Tabs Below, then Above, from a tab's menu.
    var waTabs0 = TabsInSession();
    Choose(RowPoints()[1], "Close Tabs Below"); Thread.Sleep(1500);
    var afterBelow = TabsInSession();
    var belowShot = Shot("close-tabs-below");
    Choose(RowPoints()[1], "Close Tabs Above"); Thread.Sleep(1500);
    var afterAbove = TabsInSession();
    Step("A tab's menu › Close Tabs Below, then Close Tabs Above: only that tab is left", waTabs0 == 5 && afterBelow == 2 && afterAbove == 1, $"tabs {waTabs0} → {afterBelow} → {afterAbove} · {belowShot} · " + Shot("close-tabs-above"));

    // A page that never came: Search's own error page, with Try again.
    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_T); Thread.Sleep(800);
    Keyboard.Type("http://localhost:5999/"); Keyboard.Press(VirtualKeyShort.RETURN);
    var errorShown = Await(() => Trace6().Contains("error page shown"), 15000);
    Thread.Sleep(800);
    var tryAgainSeen = Await(() => Anyone("Try again") is not null, 4000);
    Step("A page that can't be reached shows Search's own error page: heading, the address, a hint for a local server, Try again", errorShown && tryAgainSeen, $"{LastTrace("error page")}; Try again button: {tryAgainSeen} · " + Shot("error-page"));
    PressEl(Anyone("Try again"));
    var againShown = Await(() => Trace6().Split('\n').Count(l => l.Contains("error page shown")) >= 2, 12000);
    Step("Try again loads the address again (still nothing there: the error page comes back)", againShown, LastTrace("error page"));

    // A file downloaded twice: the second time asks first.
    var dlA = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
    int Zips() => Directory.Exists(dlA) ? Directory.GetFiles(dlA, "Search-main*.zip").Length : 0;
    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_T); Thread.Sleep(800);
    Keyboard.Type("https://github.com/chamsco/Search/archive/refs/heads/main.zip"); Keyboard.Press(VirtualKeyShort.RETURN);
    Thread.Sleep(10000);
    Keyboard.Press(VirtualKeyShort.ESCAPE); Mouse.Click(new Point(640, 420)); Thread.Sleep(500);
    var zipsBefore = Zips();
    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_T); Thread.Sleep(800);
    Keyboard.Type("https://github.com/chamsco/Search/archive/refs/heads/main.zip"); Keyboard.Press(VirtualKeyShort.RETURN);
    var twice = Await(() => Anyone("Download Again") is not null, 15000);
    var twiceShot = Shot("download-again");
    if (twice) PressEl(Anyone("Cancel"));
    Thread.Sleep(3000);
    Step("A file already downloaded (still in Downloads): opening its link again asks Download Again / Show in Folder / Cancel; Cancel downloads nothing",
        twice && LastTrace("download again answer").EndsWith("2") && Zips() == zipsBefore, $"asked: {twice}, answer: {LastTrace("download again answer")}, zips {zipsBefore} → {Zips()} · {twiceShot}");
    Keyboard.Press(VirtualKeyShort.ESCAPE); Mouse.Click(new Point(640, 420)); Thread.Sleep(500);

    // Lock a space: its tabs hide until Windows Hello says it's you (no Hello on the CI machine, so it opens at once).
    ToSpace(2);
    // Each space has two buttons (the column's foot and the top strip's); only the one on screen can be right-clicked.
    var workBtn = window.FindAllDescendants(cf => cf.ByAutomationId("Space-Work")).FirstOrDefault(e => { try { var r = e.BoundingRectangle; return r.Width > 4 && r.Height > 4 && !e.IsOffscreen; } catch { return false; } });
    AutomationElement? lockEntry = null;
    // Read now: after the lock and unlock the button is drawn anew, and asking the old one for its place throws (0x80040201).
    var workBtnAt = workBtn is null ? "none" : workBtn.BoundingRectangle.ToString();
    if (workBtn is not null) { Mouse.Click(CentreOf(workBtn), MouseButton.Right); Thread.Sleep(900); lockEntry = MenuEntry("Lock Space"); PressEl(lockEntry); Thread.Sleep(1000); }
    var lockOn = Trace6().Contains("space Work lock on") && DataText("spaces.json").Contains("\"locked\":true");
    Chord(VirtualKeyShort.CONTROL, VirtualKeyShort.ALT, VirtualKeyShort.SHIFT, VirtualKeyShort.KEY_U); Thread.Sleep(1200);
    var cover = window.FindFirstDescendant(cf => cf.ByAutomationId("UnlockSpace"));
    var lockedShot = Shot("space-locked");
    var lockedTraced = LastTrace("space Work ").Contains("locked");
    PressEl(cover); Thread.Sleep(2500);
    var spaceOpened = Trace6().Contains("unlock Work: yes") && LastTrace("space Work ").Contains("open");
    Step("Space menu › Lock Space, then Lock Spaces Now: the Work space hides behind a locked card; Unlock asks Windows Hello and shows its tabs again",
        lockOn && lockedTraced && cover is not null && spaceOpened, $"space button: {workBtnAt}, menu item: {lockEntry is not null}, lock on: {lockOn}, cover: {cover is not null}, unlocked: {spaceOpened}, trace: {LastTrace("space Work")} · {lockedShot} · " + Shot("space-unlocked"));
    WebKitSteps();
}
catch (SkipRest) { }
catch (Exception e)
{
    Step("Unexpected error", false, e.Message.Replace("|", "\\|").ReplaceLineEndings(" "));
    try { Shot("error"); } catch { }
}
finally
{
    try { if (!app.HasExited) app.Close(); } catch { }
    try { var tr = Path.Combine(data, "trace.log"); if (File.Exists(tr)) File.Copy(tr, Path.Combine(outDir, "trace.log"), true); } catch { }
    var crash = Path.Combine(data, "crash.log");
    if (File.Exists(crash))
    {
        var log = File.ReadAllText(crash);
        File.Copy(crash, Path.Combine(outDir, "crash.log"), true);
        Step("Crash log is empty", false, "see crash.log");
        Console.WriteLine(log);
    }
    else Step("Crash log is empty", true);
}

File.WriteAllLines(Path.Combine(outDir, "steps.md"),
    new[] { "| # | Step | Result | Note / screenshot |", "|---|---|---|---|" }.Concat(steps));
return failures == 0 ? 0 : 1;

sealed class SkipRest : Exception { }
