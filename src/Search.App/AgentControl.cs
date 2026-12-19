using System.IO;
using System.IO.Pipes;
using System.Reflection;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;
using Search.Core;

namespace Search.App;

/// <summary>
/// The app side of search-cli (docs/CLI.md): a named pipe only this Windows account can open, one JSON
/// request a connection, commands run one at a time on the UI thread. Pages are read and driven through
/// the engine's own DevTools calls (Runtime.evaluate, Input.dispatch*, Page.captureScreenshot), so a click
/// is a real click and nothing listens on a port. Nothing runs unless Settings › General › Let agents
/// control Search is on.
/// </summary>
static class AgentControl
{
    /// <summary>Where the page script keeps itself: a new name every run, not enumerable.</summary>
    static readonly string Key = "__search_agent_" + Guid.NewGuid().ToString("N")[..12];
    static readonly string Script = LoadScript();
    static readonly SemaphoreSlim gate = new(1, 1);
    static readonly Dictionary<string, Session> sessions = [];
    /// <summary>Per tab, the next ref number, so numbers keep rising across pages and an old ref never names a new element.</summary>
    static readonly Dictionary<Guid, int> nextRef = [];
    static readonly HashSet<CoreWebView2> focusEmulated = [];
    static Dispatcher ui = null!;
    static string? caller;

    sealed class Session
    {
        public Guid? Tab;
        public readonly HashSet<Guid> Opened = [];
    }

    sealed class Ctx(ControlRequest req, Session session)
    {
        public ControlRequest Req { get; } = req;
        public Session Session { get; } = session;
        public MainWindow? Window;
        public Tab? Tab;
        public CoreWebView2 Core => Tab?.View?.CoreWebView2 ?? throw new ControlException("tab_not_ready", "The tab's page isn't loaded yet. Try again in a moment");
    }

    static string LoadScript()
    {
        using var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("Search.App.AgentScript.js")!;
        using var r = new StreamReader(s);
        return r.ReadToEnd().Trim().TrimEnd(';');
    }

    // MARK: - the pipe

    public static void Start(Dispatcher dispatcher)
    {
        ui = dispatcher;
        _ = Serve(ControlWire.PipeName());
    }

    static NamedPipeServerStream NewServer(string name)
    {
        // This account only, and never from another machine.
        var security = new PipeSecurity();
        var me = WindowsIdentity.GetCurrent().User!;
        security.AddAccessRule(new PipeAccessRule(me, PipeAccessRights.ReadWrite | PipeAccessRights.CreateNewInstance | PipeAccessRights.Synchronize, AccessControlType.Allow));
        security.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.NetworkSid, null), PipeAccessRights.FullControl, AccessControlType.Deny));
        return NamedPipeServerStreamAcl.Create(name, PipeDirection.InOut, NamedPipeServerStream.MaxAllowedServerInstances,
            PipeTransmissionMode.Byte, PipeOptions.Asynchronous, 0, 0, security);
    }

    static async Task Serve(string name)
    {
        while (true)
        {
            NamedPipeServerStream server;
            try
            {
                server = NewServer(name);
                await server.WaitForConnectionAsync();
            }
            catch (Exception ex) { App.Log(ex); await Task.Delay(1000); continue; }
            _ = Task.Run(() => Handle(server));
        }
    }

    static async Task Handle(NamedPipeServerStream server)
    {
        await using var _ = server;
        try
        {
            var reader = new StreamReader(server, new UTF8Encoding(false), false, 65536, leaveOpen: true);
            var line = await ReadLine(reader);
            ControlReply reply;
            ControlRequest? req = null;
            try { req = JsonSerializer.Deserialize<ControlRequest>(line ?? "", ControlWire.Json); } catch (JsonException) { }
            reply = req is null ? ControlReply.Fail("bad_request", "Not a request Search understands. Update search-cli to match this Search")
                : await Run(req);
            var bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(reply, ControlWire.Json) + "\n");
            await server.WriteAsync(bytes);
            await server.FlushAsync();
            server.WaitForPipeDrain();
        }
        catch (IOException) { /* search-cli went away (Ctrl-C) */ }
        catch (Exception ex) { App.Log(ex); }
    }

    static async Task<string?> ReadLine(StreamReader reader)
    {
        var sb = new StringBuilder();
        var buf = new char[8192];
        while (true)
        {
            var n = await reader.ReadAsync(buf);
            if (n == 0) return sb.Length > 0 ? sb.ToString() : null;
            var nl = Array.IndexOf(buf, '\n', 0, n);
            sb.Append(buf, 0, nl < 0 ? n : nl);
            if (nl >= 0) return sb.ToString();
            if (sb.Length > ControlWire.MaxLine) return null;
        }
    }

    static async Task<ControlReply> Run(ControlRequest req)
    {
        if (req.V != ControlWire.Version)
            return ControlReply.Fail("version_mismatch", $"search-cli speaks version {req.V} and this Search speaks {ControlWire.Version}. Update both to the same release");
        if (req.Argv.Count == 0) return ControlReply.Fail("usage_error", "No command. Run search-cli --help");
        var on = await ui.InvokeAsync(() => Shared.Prefs.Data.AgentControl);
        if (req.Argv[0] == "status") return await ui.InvokeAsync(() => Status(on));
        if (!on) return ControlReply.Fail("control_off", "Agent control is off. Turn on Settings › General › Let agents control Search, then run the command again");
        var timeout = Math.Clamp(req.TimeoutMs ?? 120_000, 1000, 600_000);
        if (!await gate.WaitAsync(TimeSpan.FromSeconds(30))) return ControlReply.Fail("session_busy", "Another command is still running in Search. Try again when it ends");
        try
        {
            var work = ui.InvokeAsync(() => Exec(req)).Task.Unwrap();
            var done = await Task.WhenAny(work, Task.Delay(timeout));
            if (done != work) return ControlReply.Fail("command_timeout", $"The command took longer than {timeout / 1000} s; if it changed something, it may or may not have happened");
            return await work;
        }
        finally { gate.Release(); }
    }

    static ControlReply Status(bool on)
    {
        var windows = Application.Current.Windows.OfType<MainWindow>().ToList();
        var data = new { app = "Search", version = Version.Current, control = on, protocol = ControlWire.Version, windows = windows.Count, tabs = windows.Sum(w => w.AgentTabs.Count) };
        return ControlReply.Ok($"Search {Version.Current} is running: {windows.Count} window(s), {data.tabs} tab(s). Agent control is {(on ? "on" : "off (Settings › General › Let agents control Search)")}", data);
    }

    // MARK: - commands

    static readonly HashSet<string> PageCommands =
    [
        "snapshot", "click", "dblclick", "hover", "fill", "type", "press", "key", "select", "check", "uncheck", "scroll", "scrollintoview",
        "get", "is", "read", "eval", "wait", "screenshot", "back", "forward", "reload", "open", "goto", "navigate",
    ];

    static async Task<ControlReply> Exec(ControlRequest req)
    {
        caller = req.Caller;
        if (!sessions.TryGetValue(req.Session, out var session)) sessions[req.Session] = session = new Session();
        var cmd = req.Argv[0];
        if (cmd == "batch") return await Batch(req, session);
        var c = new Ctx(req, session);
        try
        {
            return await One(c, cmd, req.Argv.Skip(1).ToList());
        }
        catch (ControlException e) { return ControlReply.Fail(e.Code, e.Message); }
        catch (Exception e) { App.Log(e); return ControlReply.Fail("command_failed", e.Message); }
    }

    static async Task<ControlReply> One(Ctx c, string cmd, List<string> argv)
    {
        var a = Args.Parse(argv);
        if (PageCommands.Contains(cmd) && cmd is not ("open" or "goto" or "navigate"))
        {
            await Target(c, page: true);
            c.Window!.ShowAgentPill(Callers.Pill(caller));
        }
        switch (cmd)
        {
            case "tabs": return Tabs(c);
            case "tab": return await TabCommand(c, a);
            case "windows": return Windows();
            case "close": return CloseSession(c);
            case "history": return History(a);
            case "open": case "goto": case "navigate": return await Open(c, a);
            case "back": case "forward": case "reload": return await Move(c, cmd);
            case "snapshot": return await Snapshot(c, a);
            case "click": case "dblclick": return await Click(c, a, cmd == "dblclick");
            case "hover": return await Hover(c, a);
            case "fill": case "type": return await Fill(c, a, cmd == "fill");
            case "press": case "key": return await Press(c, a);
            case "select": return await Select(c, a);
            case "check": case "uncheck": return await Check(c, a, cmd == "check");
            case "scroll": return await Scroll(c, a);
            case "scrollintoview": return await ScrollIntoView(c, a);
            case "get": return await Get(c, a);
            case "is": return await Is(c, a);
            case "read": return await Read(c, a);
            case "eval": return await Eval(c, a);
            case "wait": return await Wait(c, a);
            case "screenshot": return await Screenshot(c, a);
            default: throw new ControlException("unknown_command", $"Unknown command: {cmd}. Run search-cli --help for the list");
        }
    }

    static async Task<ControlReply> Batch(ControlRequest req, Session session)
    {
        var a = Args.Parse(req.Argv.Skip(1));
        var lines = a.Pos.Count > 0 ? [a.Pos] : Words.Lines(req.Stdin ?? "");
        if (lines.Count == 0) return ControlReply.Fail("usage_error", "batch reads commands from stdin, one a line (or a JSON array of words a line)");
        var bail = a.Has("--bail");
        var text = new StringBuilder();
        var results = new List<object>();
        var failed = false;
        foreach (var words in lines)
        {
            if (words.Count == 0) continue;
            if (failed && bail) { results.Add(new { command = words, success = false, code = "not_run", error = "an earlier line failed (--bail)" }); continue; }
            if (words[0] == "batch") { results.Add(new { command = words, success = false, code = "usage_error", error = "batch can't run inside a batch" }); failed = true; continue; }
            var sub = new ControlRequest { Argv = words, Session = req.Session, Tab = req.Tab, Caller = req.Caller, Cwd = req.Cwd };
            ControlReply r;
            try { r = await One(new Ctx(sub, session), words[0], words.Skip(1).ToList()); }
            catch (ControlException e) { r = ControlReply.Fail(e.Code, e.Message); }
            catch (Exception e) { App.Log(e); r = ControlReply.Fail("command_failed", e.Message); }
            if (!r.Success) failed = true;
            if (text.Length > 0) text.Append("\n\n");
            text.Append("> ").Append(string.Join(' ', words.Select(Quote))).Append('\n');
            text.Append(r.Success ? r.Text : $"✗ {r.Error} ({r.Code})");
            results.Add(new { command = words, success = r.Success, data = r.Data, text = r.Text, error = r.Error, code = r.Code });
        }
        var reply = ControlReply.Ok(text.ToString(), results);
        if (failed) { reply.Success = false; reply.Code = "batch_failed"; reply.Error = "a line failed"; }
        return reply;
    }

    static string Quote(string w) => w.Length > 0 && w.All(ch => char.IsLetterOrDigit(ch) || "@-_./:=#".Contains(ch)) ? w : "\"" + w.Replace("\"", "\\\"") + "\"";

    // MARK: - tabs and windows

    static string ShortId(Tab t) => "t-" + t.Id.ToString("N")[..8];

    static IEnumerable<(MainWindow W, Tab T)> AllTabs() =>
        Application.Current.Windows.OfType<MainWindow>().SelectMany(w => w.AgentTabs.Select(t => (w, t)));

    static MainWindow FrontWindow() =>
        Application.Current.Windows.OfType<MainWindow>().FirstOrDefault(w => w.IsActive)
        ?? Application.Current.Windows.OfType<MainWindow>().FirstOrDefault()
        ?? throw new ControlException("no_window", "Search has no window open");

    static (MainWindow, Tab)? Find(string spec, MainWindow? within)
    {
        var all = AllTabs().ToList();
        if (spec.StartsWith("t-", StringComparison.OrdinalIgnoreCase))
            return all.FirstOrDefault(x => ShortId(x.T).Equals(spec, StringComparison.OrdinalIgnoreCase)) is { T: not null } hit ? hit : null;
        if (int.TryParse(spec, out var n))
        {
            var w = within ?? FrontWindow();
            var list = w.AgentTabs;
            return n >= 1 && n <= list.Count ? (w, list[n - 1]) : null;
        }
        return null;
    }

    /// <summary>
    /// The tab a command acts on: --tab, else the one this session is on, else the tab in front. Page commands
    /// bring it to the front of its window, since a hidden page doesn't draw and can't be clicked or captured.
    /// </summary>
    static async Task Target(Ctx c, bool page)
    {
        if (c.Req.Tab is { Length: > 0 } spec)
        {
            var hit = Find(spec, null) ?? throw new ControlException("tab_not_found", $"No tab {spec}. search-cli tabs lists them");
            (c.Window, c.Tab) = hit;
        }
        else if (c.Session.Tab is Guid id && AllTabs().FirstOrDefault(x => x.T.Id == id) is { T: not null } mine) (c.Window, c.Tab) = mine;
        else
        {
            var w = FrontWindow();
            c.Window = w;
            c.Tab = w.AgentLive ?? throw new ControlException("tab_not_found", "No tab is open. Run open <url>");
        }
        c.Session.Tab = c.Tab!.Id;
        if (!page) return;
        if (c.Tab.IsBlank) throw new ControlException("blank_tab", "The tab is empty. Run open <url> first");
        if (MainWindow.AgentOffLimits(c.Tab.Url)) throw new ControlException("policy_refused", "That tab shows one of Search's own pages (Settings, Passwords, History…), which agents can't read or drive");
        c.Window.AgentShow(c.Tab);
        await Ready(c.Tab, 15000);
        if (MainWindow.AgentOffLimits(c.Core.Source)) throw new ControlException("policy_refused", "That tab shows one of Search's own pages, which agents can't read or drive");
        if (focusEmulated.Add(c.Core))
        {
            // The page acts as if it had the keyboard even while you work in another window.
            try { await c.Core.CallDevToolsProtocolMethodAsync("Emulation.setFocusEmulationEnabled", "{\"enabled\":true}"); } catch { }
        }
    }

    /// <summary>Waits for a tab's engine to exist and its page to be read to the end (or to have been loading long enough).</summary>
    static async Task Ready(Tab t, int ms)
    {
        var until = DateTime.UtcNow.AddMilliseconds(ms);
        while (t.View?.CoreWebView2 is null)
        {
            if (DateTime.UtcNow > until) throw new ControlException("tab_not_ready", "The tab's page didn't start in time");
            await Task.Delay(100);
        }
        var core = t.View.CoreWebView2;
        var interactiveSince = DateTime.MaxValue;
        while (DateTime.UtcNow < until)
        {
            string state;
            try { state = (await core.ExecuteScriptAsync("document.readyState")).Trim('"'); } catch { state = ""; }
            var gotThere = core.Source is { Length: > 0 } s && s != "about:blank" || t.Url == "about:blank";
            if (state == "complete" && gotThere) return;
            if (state == "interactive" && gotThere) { if (interactiveSince == DateTime.MaxValue) interactiveSince = DateTime.UtcNow; if ((DateTime.UtcNow - interactiveSince).TotalSeconds > 3) return; }
            await Task.Delay(150);
        }
    }

    static object TabData(MainWindow w, Tab t, int index) => new
    {
        id = ShortId(t), index, title = t.Label, url = t.IsBlank ? "" : t.Url, active = w.AgentLive == t, pinned = t.IsPin,
        asleep = t.Asleep, space = w.AgentSpace, window = w.AgentWindowId == Guid.Empty ? "main" : w.AgentWindowId.ToString("N")[..8],
    };

    static ControlReply Tabs(Ctx c)
    {
        var windows = Application.Current.Windows.OfType<MainWindow>().ToList();
        var data = new List<object>();
        var sb = new StringBuilder();
        foreach (var w in windows)
        {
            if (windows.Count > 1) sb.Append($"window {(w.AgentWindowId == Guid.Empty ? "main" : w.AgentWindowId.ToString("N")[..8])} · space {w.AgentSpace}\n");
            var list = w.AgentTabs;
            for (var i = 0; i < list.Count; i++)
            {
                var t = list[i];
                data.Add(TabData(w, t, i + 1));
                var marks = new List<string>();
                if (w.AgentLive == t) marks.Add("active");
                if (t.IsPin) marks.Add("pinned");
                if (c.Session.Tab == t.Id) marks.Add("this session");
                if (MainWindow.AgentOffLimits(t.Url)) marks.Add("Search's own page");
                sb.Append($"{i + 1}. [{ShortId(t)}] {AgentSnapshot.Clip(t.Label)}{(t.IsBlank ? "" : " — " + AgentSnapshot.Redact(t.Url))}{(marks.Count > 0 ? " (" + string.Join(", ", marks) + ")" : "")}\n");
            }
        }
        return ControlReply.Ok(sb.ToString().TrimEnd('\n'), data);
    }

    static ControlReply Windows()
    {
        var windows = Application.Current.Windows.OfType<MainWindow>().ToList();
        var data = windows.Select(w => new { id = w.AgentWindowId == Guid.Empty ? "main" : w.AgentWindowId.ToString("N")[..8], active = w.IsActive, space = w.AgentSpace, tabs = w.AgentTabs.Count, title = w.Title }).ToList();
        return ControlReply.Ok(string.Join('\n', data.Select(d => $"{d.id}: {d.title} · space {d.space} · {d.tabs} tab(s){(d.active ? " (active)" : "")}")), data);
    }

    static async Task<ControlReply> TabCommand(Ctx c, Args a)
    {
        var sub = a.Pos.FirstOrDefault() ?? "list";
        switch (sub)
        {
            case "list": return Tabs(c);
            case "new":
            {
                var w = c.Req.Tab is { Length: > 0 } ? (Find(c.Req.Tab, null)?.Item1 ?? FrontWindow()) : FrontWindow();
                Tab t;
                if (a.Pos.Count > 1) { t = w.AgentOpen(a.Pos[1], forceNew: true); }
                else t = w.AgentNewTab();
                c.Session.Tab = t.Id; c.Session.Opened.Add(t.Id);
                if (!t.IsBlank) { w.ShowAgentPill(Callers.Pill(caller)); await Ready(t, 20000); }
                return ControlReply.Ok($"✓ new tab [{ShortId(t)}]{(t.IsBlank ? "" : " " + t.Url)}", TabData(w, t, w.AgentTabs.ToList().IndexOf(t) + 1));
            }
            case "close":
            {
                (MainWindow, Tab) hit;
                if (a.Pos.Count > 1) hit = Find(a.Pos[1], null) ?? throw new ControlException("tab_not_found", $"No tab {a.Pos[1]}");
                else { await Target(c, page: false); hit = (c.Window!, c.Tab!); }
                hit.Item1.AgentClose(hit.Item2);
                c.Session.Opened.Remove(hit.Item2.Id);
                if (c.Session.Tab == hit.Item2.Id) c.Session.Tab = null;
                return ControlReply.Ok($"✓ closed [{ShortId(hit.Item2)}]");
            }
            case "active":
            {
                await Target(c, page: false);
                c.Window!.AgentShow(c.Tab!);
                return ControlReply.Ok($"✓ [{ShortId(c.Tab!)}] is in front");
            }
            default:
            {
                var hit = Find(sub, null) ?? throw new ControlException("tab_not_found", $"No tab {sub}. Write a position (tab 2) or an id (tab t-1a2b3c4d); tabs lists them");
                c.Session.Tab = hit.Item2.Id;
                hit.Item1.AgentShow(hit.Item2);
                return ControlReply.Ok($"✓ this session now works in [{ShortId(hit.Item2)}] {AgentSnapshot.Clip(hit.Item2.Label)}", TabData(hit.Item1, hit.Item2, hit.Item1.AgentTabs.ToList().IndexOf(hit.Item2) + 1));
            }
        }
    }

    static ControlReply CloseSession(Ctx c)
    {
        var closed = 0;
        foreach (var (w, t) in AllTabs().Where(x => c.Session.Opened.Contains(x.T.Id)).ToList()) { w.AgentClose(t); closed++; }
        c.Session.Opened.Clear();
        c.Session.Tab = null;
        foreach (var w in Application.Current.Windows.OfType<MainWindow>()) w.HideAgentPill();
        return ControlReply.Ok($"✓ session ended; closed {closed} tab(s) it opened", new { closed });
    }

    static ControlReply History(Args a)
    {
        var days = a.Int("--days") ?? 1;
        var limit = a.Int("--limit") ?? 200;
        var since = DateTime.UtcNow.AddDays(-Math.Max(0, days));
        var visits = Shared.HistoryOf(Spaces.PersonalId).All.Where(v => v.Last >= since).OrderByDescending(v => v.Last);
        var list = (limit > 0 ? visits.Take(limit) : visits).ToList();
        var text = string.Join('\n', list.Select(v => $"{v.Last.ToLocalTime():yyyy-MM-dd HH:mm} {AgentSnapshot.Clip(v.Title)} — {v.Url}"));
        return ControlReply.Ok(text.Length > 0 ? text : $"No pages visited in the last {days} day(s)", list.Select(v => new { url = v.Url, title = v.Title, visits = v.Count, last = v.Last }));
    }

    // MARK: - navigation

    static async Task<ControlReply> Open(Ctx c, Args a)
    {
        var typed = a.Pos.FirstOrDefault() ?? throw new ControlException("usage_error", "open <url>");
        if (MainWindow.AgentOffLimits(typed)) throw new ControlException("policy_refused", "Agents can't open Search's own pages (Settings, Passwords, History…)");
        Tab t; MainWindow w;
        var forceNew = a.Has("--new");
        if (!forceNew && (c.Req.Tab is { Length: > 0 } || c.Session.Tab is not null && AllTabs().Any(x => x.T.Id == c.Session.Tab)))
        {
            await Target(c, page: false);
            w = c.Window!; t = c.Tab!;
            if (t.IsBlank || MainWindow.AgentOffLimits(t.Url)) { t = w.AgentOpen(typed, forceNew: !t.IsBlank); c.Session.Opened.Add(t.Id); }
            else
            {
                w.AgentShow(t);
                await Ready(t, 15000);
                var before = t.View!.CoreWebView2.Source;
                var nav = Navigated(t.View.CoreWebView2);
                w.AgentNavigate(t, typed);
                await Task.WhenAny(nav, Task.Delay(20000));
                _ = before;
            }
        }
        else
        {
            // The session's first page goes in a tab of its own, so the agent never takes over the one you're reading.
            w = FrontWindow();
            t = w.AgentOpen(typed, forceNew);
            c.Session.Opened.Add(t.Id);
        }
        c.Session.Tab = t.Id; c.Window = w; c.Tab = t;
        w.ShowAgentPill(Callers.Pill(caller));
        await Ready(t, 20000);
        if (a.Has("--no-changes")) return ControlReply.Ok($"✓ {t.View?.CoreWebView2?.Source ?? t.Url}");
        return await PageReport(c, "✓ opened");
    }

    static Task Navigated(CoreWebView2 core)
    {
        var done = new TaskCompletionSource();
        void H(object? s, CoreWebView2NavigationCompletedEventArgs e) { core.NavigationCompleted -= H; done.TrySetResult(); }
        core.NavigationCompleted += H;
        return done.Task;
    }

    static async Task<ControlReply> Move(Ctx c, string how)
    {
        var core = c.Core;
        if (how == "back" && !core.CanGoBack) throw new ControlException("no_history", "Nothing to go back to");
        if (how == "forward" && !core.CanGoForward) throw new ControlException("no_history", "Nothing to go forward to");
        var nav = Navigated(core);
        if (how == "back") core.GoBack(); else if (how == "forward") core.GoForward(); else core.Reload();
        await Task.WhenAny(nav, Task.Delay(20000));
        await Ready(c.Tab!, 10000);
        return await PageReport(c, "✓ " + how);
    }

    /// <summary>The page an action landed on: its address and title, what can be done there, and the start of its text, so no snapshot is needed next.</summary>
    static async Task<ControlReply> PageReport(Ctx c, string head)
    {
        var snap = await Snap(c, interactive: true);
        var sb = new StringBuilder(head).Append('\n');
        sb.Append("url: ").Append(AgentSnapshot.Redact(snap.Url)).Append('\n');
        sb.Append("title: ").Append(snap.Title).Append('\n');
        if (snap.Nodes.Count > 0) sb.Append(AgentSnapshot.Render(snap.Nodes.Take(150).ToList(), 8000, out _)).Append('\n');
        if (snap.Nodes.Count > 150) sb.Append($"… {snap.Nodes.Count - 150} more: snapshot -i\n");
        var text = await Call(c, "read", null, 1500);
        if (text.ValueKind == JsonValueKind.String && text.GetString() is { Length: > 0 } t) sb.Append("text:\n").Append(t);
        return ControlReply.Ok(sb.ToString().TrimEnd('\n'), new { url = snap.Url, title = snap.Title, nodes = snap.Nodes });
    }

    // MARK: - reading

    sealed record Snapped(List<SnapNode> Nodes, string Url, string Title, string Doc);

    static async Task<Snapped> Snap(Ctx c, bool interactive, string? scope = null, int? depth = null)
    {
        var v = await Call(c, "snap", new { interactive, scope, depth });
        var nodes = v.GetProperty("nodes").Deserialize<List<SnapNode>>(ControlWire.Json) ?? [];
        return new Snapped(nodes, v.GetProperty("url").GetString() ?? "", v.GetProperty("title").GetString() ?? "", v.GetProperty("doc").GetString() ?? "");
    }

    static async Task<ControlReply> Snapshot(Ctx c, Args a)
    {
        var interactive = a.Has("-i", "--interactive");
        var snap = await Snap(c, interactive, a.Value("-s", "--selector"), a.Int("-d", "--depth"));
        var max = a.Int("--max-output") ?? (a.Has("--full") ? 0 : 12000);
        var body = AgentSnapshot.Render(snap.Nodes, max, out _);
        var head = $"page: {snap.Title} — {AgentSnapshot.Redact(snap.Url)}";
        if (snap.Nodes.Count == 0) body = interactive ? "(nothing on this page can be clicked or typed in)" : "(empty)";
        return ControlReply.Ok(head + "\n" + body, new { url = snap.Url, title = snap.Title, refs = snap.Nodes.Where(n => n.Ref is not null).ToDictionary(n => "e" + n.Ref, n => new { role = n.Role, name = n.Name }), nodes = snap.Nodes });
    }

    static async Task<ControlReply> Get(Ctx c, Args a)
    {
        var what = a.Pos.FirstOrDefault() ?? throw new ControlException("usage_error", "get text|html|value|attr|box|count|title|url [selector] [attribute]");
        var sel = a.Pos.ElementAtOrDefault(1);
        if (what is not ("title" or "url") && sel is null) throw new ControlException("usage_error", $"get {what} <selector>");
        var v = await Call(c, "get", what, sel, a.Pos.ElementAtOrDefault(2));
        var text = v.ValueKind switch { JsonValueKind.String => v.GetString()!, JsonValueKind.Null => "(none)", _ => v.GetRawText() };
        if (what == "html" && text.Length > 40000) text = text[..40000] + "\n… cut at 40,000 characters";
        return ControlReply.Ok(text, new { value = v });
    }

    static async Task<ControlReply> Is(Ctx c, Args a)
    {
        var what = a.Pos.ElementAtOrDefault(0); var sel = a.Pos.ElementAtOrDefault(1);
        if (what is null || sel is null) throw new ControlException("usage_error", "is visible|enabled|checked|focused <selector>");
        var v = await Call(c, "is", what, sel);
        return ControlReply.Ok(v.ValueKind == JsonValueKind.True ? "true" : "false", new { value = v.ValueKind == JsonValueKind.True });
    }

    static async Task<ControlReply> Read(Ctx c, Args a)
    {
        var max = a.Int("--max") ?? 12000;
        var v = await Call(c, "read", a.Value("-s", "--selector"), max);
        return ControlReply.Ok(v.GetString() ?? "", new { text = v.GetString() });
    }

    static async Task<ControlReply> Eval(Ctx c, Args a)
    {
        var js = a.Has("--stdin") ? c.Req.Stdin ?? "" : string.Join(' ', a.Pos);
        if (js.Trim().Length == 0) throw new ControlException("usage_error", "eval <javascript> (or eval --stdin)");
        var r = await Cdp(c.Core, "Runtime.evaluate", new { expression = js, awaitPromise = true, returnByValue = true, userGesture = true, replMode = true });
        if (r.TryGetProperty("exceptionDetails", out var ex))
            throw new ControlException("page_error", ex.TryGetProperty("exception", out var e) && e.TryGetProperty("description", out var d) ? d.GetString() ?? "the script threw" : ex.GetProperty("text").GetString() ?? "the script threw");
        var res = r.GetProperty("result");
        var value = res.TryGetProperty("value", out var val) ? val : default;
        var text = value.ValueKind switch
        {
            JsonValueKind.Undefined => res.TryGetProperty("description", out var desc) ? desc.GetString() ?? "undefined" : "undefined",
            JsonValueKind.String => value.GetString()!,
            _ => value.GetRawText(),
        };
        return ControlReply.Ok(text, new { value = value.ValueKind == JsonValueKind.Undefined ? (JsonElement?)null : value });
    }

    static async Task<ControlReply> Wait(Ctx c, Args a)
    {
        var timeout = a.Int("--timeout") ?? 10000;
        var until = DateTime.UtcNow.AddMilliseconds(timeout);
        async Task<bool> Until(Func<Task<bool>> ok)
        {
            while (DateTime.UtcNow < until) { try { if (await ok()) return true; } catch (ControlException e) when (e.Code is "not_found" or "page_error" or "tab_not_ready") { } await Task.Delay(200); }
            return false;
        }
        if (a.Pos.Count == 1 && int.TryParse(a.Pos[0], out var ms)) { await Task.Delay(Math.Clamp(ms, 0, 60000)); return ControlReply.Ok($"✓ waited {ms} ms"); }
        if (a.Value("--text") is { } text)
            return await Until(async () => (await Call(c, "textHas", text)).ValueKind == JsonValueKind.True) ? ControlReply.Ok($"✓ \"{text}\" is on the page") : throw new ControlException("timeout", $"\"{text}\" didn't appear within {timeout} ms");
        if (a.Value("--url") is { } pattern)
        {
            var rx = new System.Text.RegularExpressions.Regex("^" + System.Text.RegularExpressions.Regex.Escape(pattern).Replace("\\*", ".*") + "$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            return await Until(() => Task.FromResult(rx.IsMatch(c.Core.Source) || c.Core.Source.Contains(pattern, StringComparison.OrdinalIgnoreCase))) ? ControlReply.Ok("✓ at " + c.Core.Source) : throw new ControlException("timeout", $"The address didn't match {pattern} within {timeout} ms (it is {c.Core.Source})");
        }
        if (a.Has("--load")) { await Ready(c.Tab!, timeout); return ControlReply.Ok("✓ loaded"); }
        if (a.Value("--gone") is { } gone)
            return await Until(async () => (await Call(c, "is", "visible", gone)).ValueKind == JsonValueKind.False) ? ControlReply.Ok($"✓ {gone} is gone") : throw new ControlException("timeout", $"{gone} was still there after {timeout} ms");
        if (a.Pos.FirstOrDefault() is { } sel)
            return await Until(async () => (await Call(c, "is", "visible", sel)).ValueKind == JsonValueKind.True) ? ControlReply.Ok($"✓ {sel} is on the page") : throw new ControlException("timeout", $"{sel} didn't appear within {timeout} ms");
        throw new ControlException("usage_error", "wait <ms> | wait <selector> | wait --text <text> | wait --url <pattern> | wait --load | wait --gone <selector>");
    }

    static async Task<ControlReply> Screenshot(Ctx c, Args a)
    {
        var full = a.Has("--full");
        object args;
        if (a.Value("-s", "--selector") is { } sel)
        {
            var box = await Call(c, "box", sel);
            args = new { format = "png", captureBeyondViewport = true, clip = new { x = box.GetProperty("x").GetDouble(), y = box.GetProperty("y").GetDouble(), width = Math.Max(1, box.GetProperty("width").GetDouble()), height = Math.Max(1, box.GetProperty("height").GetDouble()), scale = 1 } };
        }
        else if (full)
        {
            var m = await Cdp(c.Core, "Page.getLayoutMetrics", new { });
            var size = m.GetProperty("cssContentSize");
            args = new { format = "png", captureBeyondViewport = true, clip = new { x = 0, y = 0, width = size.GetProperty("width").GetDouble(), height = Math.Min(16000, size.GetProperty("height").GetDouble()), scale = 1 } };
        }
        else args = new { format = "png" };
        await Task.Delay(120); // a frame for what the last action changed
        var r = await Cdp(c.Core, "Page.captureScreenshot", args);
        var bytes = Convert.FromBase64String(r.GetProperty("data").GetString()!);
        string path;
        if (a.Pos.FirstOrDefault() is { } p) path = Path.GetFullPath(Path.IsPathRooted(p) ? p : Path.Combine(c.Req.Cwd ?? Environment.CurrentDirectory, p));
        else path = Path.Combine(Directory.CreateDirectory(Store.File("Screenshots")).FullName, $"shot-{DateTime.Now:yyyyMMdd-HHmmss-fff}.png");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await File.WriteAllBytesAsync(path, bytes);
        return ControlReply.Ok($"✓ screenshot saved to {path}", new { path, bytes = bytes.Length });
    }

    // MARK: - acting

    /// <summary>
    /// Runs an action and reports what it changed: the page's interactive view before and after, compared by ref,
    /// or the new page when it navigated. An agent rarely needs another snapshot after this.
    /// </summary>
    static async Task<ControlReply> Act(Ctx c, Args a, Func<Task<string>> action)
    {
        var report = !a.Has("--no-changes");
        Snapped? before = null;
        if (report) { try { before = await Snap(c, interactive: true); } catch (ControlException) { } }
        var core = c.Core;
        var navigating = false;
        var navDone = new TaskCompletionSource();
        void Start(object? s, CoreWebView2NavigationStartingEventArgs e) => navigating = true;
        void Done(object? s, CoreWebView2NavigationCompletedEventArgs e) { if (navigating) navDone.TrySetResult(); }
        core.NavigationStarting += Start;
        core.NavigationCompleted += Done;
        string said;
        try
        {
            said = await action();
            await Task.Delay(150);
            if (navigating) await Task.WhenAny(navDone.Task, Task.Delay(20000));
        }
        finally { core.NavigationStarting -= Start; core.NavigationCompleted -= Done; }
        if (navigating) await Ready(c.Tab!, 10000);
        try { await Call(c, "quiet", 200, 1500); } catch (ControlException) { }
        if (!report) return ControlReply.Ok("✓ " + said);
        var after = await Snap(c, interactive: true);
        if (before is null || after.Doc != before.Doc || after.Url != before.Url)
        {
            var page = await PageReport(c, "✓ " + said + (before is not null && after.Url != before.Url ? $"\nchanges:\nurl: {AgentSnapshot.Redact(before.Url)} → {AgentSnapshot.Redact(after.Url)}" : ""));
            return page;
        }
        var lines = AgentSnapshot.Changes(before.Nodes, after.Nodes);
        if (after.Title != before.Title) lines.Insert(0, $"title: {before.Title} → {after.Title}");
        var text = "✓ " + said + (lines.Count == 0 ? "\nchanges: none on the page's controls" : "\nchanges:\n" + string.Join('\n', lines));
        return ControlReply.Ok(text, new { url = after.Url, title = after.Title, changes = lines });
    }

    static string Sel(Args a, string usage) =>
        a.Value("-s", "--selector") ?? a.Pos.FirstOrDefault() ?? throw new ControlException("usage_error", usage);

    static async Task<JsonElement> Point(Ctx c, string sel)
    {
        var p = await Call(c, "point", sel);
        if (p.TryGetProperty("disabled", out _)) throw new ControlException("disabled", $"{p.GetProperty("what").GetString()} is disabled");
        return p;
    }

    static async Task<ControlReply> Click(Ctx c, Args a, bool twice)
    {
        var sel = Sel(a, (twice ? "dblclick" : "click") + " <selector or @ref>");
        var button = a.Value("--button") ?? "left";
        return await Act(c, a, async () =>
        {
            var p = await Point(c, sel);
            double x = p.GetProperty("x").GetDouble(), y = p.GetProperty("y").GetDouble();
            await Mouse(c.Core, "mouseMoved", x, y);
            for (var n = 1; n <= (twice ? 2 : 1); n++)
            {
                await Mouse(c.Core, "mousePressed", x, y, button, n);
                await Mouse(c.Core, "mouseReleased", x, y, button, n);
            }
            var what = p.GetProperty("what").GetString();
            var covered = p.TryGetProperty("covered", out var cov) ? $" (note: {cov.GetString()} was on top of it, so the click may have gone there)" : "";
            return $"{(twice ? "double-clicked" : "clicked")} {what} [@e{p.GetProperty("ref").GetInt32()}]{covered}";
        });
    }

    static async Task<ControlReply> Hover(Ctx c, Args a)
    {
        var sel = Sel(a, "hover <selector or @ref>");
        return await Act(c, a, async () =>
        {
            var p = await Point(c, sel);
            await Mouse(c.Core, "mouseMoved", p.GetProperty("x").GetDouble(), p.GetProperty("y").GetDouble());
            return $"hovering over {p.GetProperty("what").GetString()}";
        });
    }

    static async Task<ControlReply> Fill(Ctx c, Args a, bool replace)
    {
        string sel; string text;
        if (a.Value("-s", "--selector") is { } s) { sel = s; text = string.Join(' ', a.Pos); }
        else
        {
            if (a.Pos.Count < 1) throw new ControlException("usage_error", (replace ? "fill" : "type") + " <selector or @ref> <text>");
            sel = a.Pos[0]; text = string.Join(' ', a.Pos.Skip(1));
        }
        return await Act(c, a, async () =>
        {
            var f = await Call(c, "focus", sel, replace);
            if (f.GetProperty("native").GetBoolean())
            {
                await Call(c, "setValue", sel, text);
            }
            else if (text.Length > 0) await Cdp(c.Core, "Input.insertText", new { text });
            else if (replace) await PressKey(c.Core, KeyChord.Parse("Backspace")!);
            var now = await Call(c, "valueOf", "@e" + f.GetProperty("ref").GetInt32());
            var what = f.GetProperty("what").GetString();
            var shown = what?.Contains("password", StringComparison.OrdinalIgnoreCase) == true ? "(hidden)" : $"\"{AgentSnapshot.Clip(text)}\"";
            var differs = replace && now.ValueKind == JsonValueKind.String && now.GetString() != text && !what!.Contains("password", StringComparison.OrdinalIgnoreCase)
                ? $" (the field now reads \"{AgentSnapshot.Clip(now.GetString()!)}\")" : "";
            return $"{(replace ? "filled" : "typed into")} {what} [@e{f.GetProperty("ref").GetInt32()}] with {shown}{differs}";
        });
    }

    static async Task<ControlReply> Press(Ctx c, Args a)
    {
        var name = a.Pos.FirstOrDefault() ?? throw new ControlException("usage_error", "press <key> (Enter, Tab, Escape, Control+a …)");
        var chord = KeyChord.Parse(name) ?? throw new ControlException("bad_value", $"Not a key: {name}. Keys: {KeyChord.Known}");
        return await Act(c, a, async () =>
        {
            if (a.Pos.ElementAtOrDefault(1) is { } target) await Call(c, "focus", target, false);
            await PressKey(c.Core, chord);
            return "pressed " + name;
        });
    }

    static async Task<ControlReply> Select(Ctx c, Args a)
    {
        if (a.Pos.Count < 2) throw new ControlException("usage_error", "select <selector or @ref> <value or label> [more values]");
        return await Act(c, a, async () =>
        {
            var v = await Call(c, "select", a.Pos[0], a.Pos.Skip(1).ToArray());
            return "selected " + string.Join(", ", v.EnumerateArray().Select(x => $"\"{x.GetString()}\"")) + " in " + a.Pos[0];
        });
    }

    static async Task<ControlReply> Check(Ctx c, Args a, bool on)
    {
        var sel = Sel(a, (on ? "check" : "uncheck") + " <selector or @ref>");
        return await Act(c, a, async () =>
        {
            if ((await Call(c, "checked", sel)).ValueKind == (on ? JsonValueKind.True : JsonValueKind.False)) return $"{sel} was already {(on ? "checked" : "unchecked")}";
            var p = await Point(c, sel);
            double x = p.GetProperty("x").GetDouble(), y = p.GetProperty("y").GetDouble();
            await Mouse(c.Core, "mouseMoved", x, y);
            await Mouse(c.Core, "mousePressed", x, y);
            await Mouse(c.Core, "mouseReleased", x, y);
            return $"{(on ? "checked" : "unchecked")} {p.GetProperty("what").GetString()}";
        });
    }

    static async Task<ControlReply> Scroll(Ctx c, Args a)
    {
        var dir = a.Pos.FirstOrDefault() ?? "down";
        var px = a.Pos.Count > 1 && int.TryParse(a.Pos[1], out var n) ? n : 600;
        double dx = 0, dy = 0;
        switch (dir) { case "down": dy = px; break; case "up": dy = -px; break; case "right": dx = px; break; case "left": dx = -px; break; default: throw new ControlException("usage_error", "scroll [up|down|left|right] [pixels] [-s selector]"); }
        return await Act(c, a, async () =>
        {
            double x, y;
            if (a.Value("-s", "--selector") is { } sel) { var p = await Call(c, "point", sel, new { noScroll = true }); x = p.GetProperty("x").GetDouble(); y = p.GetProperty("y").GetDouble(); }
            else
            {
                var vp = await Cdp(c.Core, "Page.getLayoutMetrics", new { });
                var v = vp.GetProperty("cssLayoutViewport");
                x = v.GetProperty("clientWidth").GetDouble() / 2; y = v.GetProperty("clientHeight").GetDouble() / 2;
            }
            await Cdp(c.Core, "Input.dispatchMouseEvent", new { type = "mouseWheel", x, y, deltaX = dx, deltaY = dy });
            return $"scrolled {dir} {px}px";
        });
    }

    static async Task<ControlReply> ScrollIntoView(Ctx c, Args a)
    {
        var sel = Sel(a, "scrollintoview <selector or @ref>");
        var p = await Call(c, "point", sel);
        return ControlReply.Ok($"✓ {p.GetProperty("what").GetString()} is in view");
    }

    // MARK: - the engine

    static Task Mouse(CoreWebView2 core, string type, double x, double y, string button = "left", int clicks = 1) =>
        Cdp(core, "Input.dispatchMouseEvent", type == "mouseMoved"
            ? new { type, x, y, button = "none", buttons = 0, clickCount = 0 }
            : (object)new { type, x, y, button, buttons = type == "mousePressed" ? (button == "right" ? 2 : button == "middle" ? 4 : 1) : 0, clickCount = clicks });

    static async Task PressKey(CoreWebView2 core, KeyChord k)
    {
        await Cdp(core, "Input.dispatchKeyEvent", new { type = k.Text is null ? "rawKeyDown" : "keyDown", key = k.Key, code = k.Code, windowsVirtualKeyCode = k.KeyCode, nativeVirtualKeyCode = k.KeyCode, modifiers = k.Modifiers, text = k.Text, unmodifiedText = k.Text });
        await Cdp(core, "Input.dispatchKeyEvent", new { type = "keyUp", key = k.Key, code = k.Code, windowsVirtualKeyCode = k.KeyCode, nativeVirtualKeyCode = k.KeyCode, modifiers = k.Modifiers });
    }

    static async Task<JsonElement> Cdp(CoreWebView2 core, string method, object args)
    {
        string raw;
        try { raw = await core.CallDevToolsProtocolMethodAsync(method, JsonSerializer.Serialize(args, ControlWire.Json)); }
        catch (Exception e) { throw new ControlException("engine_error", $"{method}: {e.Message}"); }
        using var doc = JsonDocument.Parse(raw);
        return doc.RootElement.Clone();
    }

    /// <summary>Calls the page script (installing it first when this page hasn't got it) and returns its value, or throws its error with the code.</summary>
    static async Task<JsonElement> Call(Ctx c, string fn, params object?[] args)
    {
        var core = c.Core;
        var start = nextRef.TryGetValue(c.Tab!.Id, out var n) ? n : 1;
        var expr = $"{Script}({JsonSerializer.Serialize(Key)},{start}).call({JsonSerializer.Serialize(fn)},{JsonSerializer.Serialize(args, ControlWire.Json)})";
        JsonElement r = default;
        for (var attempt = 0; attempt < 3; attempt++)
        {
            r = await Cdp(core, "Runtime.evaluate", new { expression = expr, awaitPromise = true, returnByValue = true });
            if (!r.TryGetProperty("exceptionDetails", out var ex)) break;
            var why = ex.TryGetProperty("exception", out var e) && e.TryGetProperty("description", out var d) ? d.GetString() : ex.GetProperty("text").GetString();
            // A page in the middle of leaving has no context to run in: give it a moment.
            if (attempt < 2 && why?.Contains("context", StringComparison.OrdinalIgnoreCase) == true) { await Task.Delay(400); continue; }
            throw new ControlException("page_error", "The page script failed: " + why);
        }
        if (!r.TryGetProperty("result", out var res) || !res.TryGetProperty("value", out var v)) throw new ControlException("page_error", "The page gave no answer (it may be navigating). Try again");
        if (v.TryGetProperty("next", out var next) && next.ValueKind == JsonValueKind.Number) nextRef[c.Tab.Id] = Math.Max(start, next.GetInt32());
        if (!v.GetProperty("ok").GetBoolean()) throw new ControlException(v.GetProperty("code").GetString() ?? "page_error", v.GetProperty("error").GetString() ?? "failed");
        return v.TryGetProperty("value", out var value) ? value.Clone() : default;
    }

    // MARK: - arguments

    sealed class Args
    {
        public List<string> Pos { get; } = [];
        readonly HashSet<string> flags = [];
        readonly Dictionary<string, string> values = [];
        static readonly HashSet<string> ValueFlags = ["-s", "--selector", "-d", "--depth", "--max-output", "--max", "--timeout", "--text", "--url", "--gone", "--button", "--limit", "--days"];

        public static Args Parse(IEnumerable<string> argv)
        {
            var a = new Args();
            var list = argv.ToList();
            var rest = false;
            for (var i = 0; i < list.Count; i++)
            {
                var w = list[i];
                if (rest) { a.Pos.Add(w); continue; }
                if (w == "--") { rest = true; continue; }
                if (ValueFlags.Contains(w))
                {
                    if (i + 1 >= list.Count) throw new ControlException("usage_error", $"{w} needs a value");
                    a.values[w] = list[++i];
                }
                else if (w.StartsWith("--") && w.Contains('=')) { var eq = w.IndexOf('='); a.values[w[..eq]] = w[(eq + 1)..]; }
                else if (w.StartsWith('-') && w.Length > 1 && !char.IsDigit(w[1])) a.flags.Add(w);
                else a.Pos.Add(w);
            }
            return a;
        }

        public bool Has(params string[] names) => names.Any(flags.Contains);
        public string? Value(params string[] names) { foreach (var n in names) if (values.TryGetValue(n, out var v)) return v; return null; }
        public int? Int(params string[] names) => Value(names) is { } v ? int.TryParse(v, out var i) ? i : throw new ControlException("bad_value", $"{names[0]} takes a number, not {v}") : null;
    }
}
