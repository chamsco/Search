using System.Diagnostics;
using System.IO.Pipes;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using Search.Core;

namespace Search.Cli;

/// <summary>
/// search-cli: drives the running Search from a terminal, for coding agents (docs/CLI.md). It parses the
/// global flags, answers the commands that need no browser (help, the skill), and sends everything else to
/// Search over its control pipe, printing the answer as text or, with --json, as {"success","data","error","code"}.
/// Exit 0 done, 1 the command failed, 2 Search can't be reached or the command line is wrong.
/// </summary>
static class Program
{
    internal static int Main(string[] argv)
    {
        Console.OutputEncoding = new UTF8Encoding(false);
        var args = argv.ToList();
        var json = Take(args, "--json") || Environment.GetEnvironmentVariable("SEARCH_CLI_JSON") == "1";
        var session = TakeValue(args, "--session") ?? Environment.GetEnvironmentVariable("SEARCH_CLI_SESSION") ?? "default";
        var tab = TakeValue(args, "--tab");
        var timeoutText = TakeValue(args, "--timeout");
        var dataDir = TakeValue(args, "--data-dir");
        if (dataDir is not null) Store.Root = Path.GetFullPath(dataDir);
        int? timeoutMs = null;
        if (timeoutText is not null)
        {
            if (!double.TryParse(timeoutText, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var s) || s <= 0 || s > 600)
                return Usage(json, "--timeout takes seconds, above 0 and up to 600");
            timeoutMs = (int)(s * 1000);
        }
        if (!System.Text.RegularExpressions.Regex.IsMatch(session, "^[A-Za-z0-9][A-Za-z0-9._-]{0,63}$"))
            return Usage(json, "--session takes 1 to 64 letters, digits, '.', '_' or '-'");

        if (args.Count == 0 || args[0] is "--help" or "-h" or "help") { Console.Out.Write(Help.Text); return 0; }
        if (args[0] is "--version" or "-V" or "version") { Console.Out.WriteLine($"{ControlWire.Command} {Version()} (protocol {ControlWire.Version})"); return 0; }
        if (args[0] is "--skill" || args is ["skill", ..] || args is ["skills", "get", ..]) { Console.Out.Write(Skills.Text()); return 0; }
        if (args[0] == "skills") return Skills.Run(args.Skip(1).ToList());
        if (args.Count > 1 && args[1] is "--help" or "-h") { Console.Out.Write(Help.For(args[0])); return 0; }

        var req = new ControlRequest
        {
            Argv = args, Session = session, Tab = tab, TimeoutMs = timeoutMs,
            Caller = CallerName(), Cwd = Environment.CurrentDirectory,
        };
        // batch with no commands on its line (only flags such as --bail) reads them from stdin.
        if ((args[0] == "batch" && args.Skip(1).All(a => a.StartsWith('-'))) || args.Contains("--stdin"))
        {
            if (!Console.IsInputRedirected) return Usage(json, args[0] == "batch" ? "batch reads its commands from stdin: pipe them in or use a heredoc" : "--stdin reads from stdin: pipe the script in");
            req.Stdin = Console.In.ReadToEnd();
            if (req.Stdin.Length == 0) return Usage(json, "stdin was empty (did the command feeding it fail?)");
        }
        return Send(req, json, (timeoutMs ?? 120_000) + 5000);
    }

    static int Send(ControlRequest req, bool json, int waitMs)
    {
        ControlReply? reply;
        try
        {
            using var pipe = new NamedPipeClientStream(".", ControlWire.PipeName(), PipeDirection.InOut, PipeOptions.CurrentUserOnly);
            try { pipe.Connect(2500); }
            catch (TimeoutException) { return Unreachable(json, "Search isn't running (or it's a build without search-cli). Open Search, then run the command again"); }
            var line = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(req, ControlWire.Json) + "\n");
            if (line.Length > ControlWire.MaxLine) return Usage(json, "the request is over 4 MB");
            pipe.Write(line);
            pipe.Flush();
            using var reader = new StreamReader(pipe, new UTF8Encoding(false));
            var read = reader.ReadLineAsync();
            if (!read.Wait(waitMs)) return Unreachable(json, "Search didn't answer in time; if the command changed something, it may or may not have happened", "daemon_timeout");
            reply = read.Result is { } text ? JsonSerializer.Deserialize<ControlReply>(text, ControlWire.Json) : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or AggregateException)
        {
            return Unreachable(json, "Lost the connection to Search: " + (e.InnerException ?? e).Message);
        }
        if (reply is null) return Unreachable(json, "Search closed the connection without an answer");
        if (json)
        {
            Console.Out.WriteLine(JsonSerializer.Serialize(new { success = reply.Success, data = reply.Data, error = reply.Error, code = reply.Code }, ControlWire.Json));
            return reply.Success ? 0 : 1;
        }
        if (reply.Text is { Length: > 0 } t) (reply.Success ? Console.Out : Console.Error).WriteLine(AgentSnapshot.Inert(t));
        if (!reply.Success && reply.Error is { } err) Console.Error.WriteLine($"✗ {AgentSnapshot.Inert(err)}{(reply.Code is { } c ? $" ({c})" : "")}");
        return reply.Success ? 0 : 1;
    }

    static int Usage(bool json, string message) => Fail(json, "usage_error", message, 2);
    static int Unreachable(bool json, string message, string code = "unreachable") => Fail(json, code, message, 2);

    static int Fail(bool json, string code, string message, int exit)
    {
        if (json) Console.Out.WriteLine(JsonSerializer.Serialize(new { success = false, data = (object?)null, error = message, code }, ControlWire.Json));
        else Console.Error.WriteLine($"✗ {message} ({code})");
        return exit;
    }

    static bool Take(List<string> args, string flag)
    {
        var i = args.IndexOf(flag);
        if (i < 0 || (args.IndexOf("--") is var end && end >= 0 && end < i)) return false;
        args.RemoveAt(i);
        return true;
    }

    static string? TakeValue(List<string> args, string flag)
    {
        for (var i = 0; i < args.Count; i++)
        {
            if (args[i] == "--") return null;
            if (args[i] == flag && i + 1 < args.Count) { var v = args[i + 1]; args.RemoveRange(i, 2); return v; }
            if (args[i].StartsWith(flag + "=")) { var v = args[i][(flag.Length + 1)..]; args.RemoveAt(i); return v; }
        }
        return null;
    }

    static string Version() => Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "0";

    // MARK: - who's calling

    /// <summary>The first known agent (or app) among this process's parents, for the pill over the page.</summary>
    static string? CallerName()
    {
        if (Environment.GetEnvironmentVariable("SEARCH_CLI_CALLER") is { Length: > 0 } named) return named;
        if (!OperatingSystem.IsWindows()) return null;
        try { return Callers.Name(ParentChain()); } catch { return null; }
    }

    static IEnumerable<string> ParentChain()
    {
        var parents = new Dictionary<int, (int Parent, string Exe)>();
        var snap = CreateToolhelp32Snapshot(2, 0);
        if (snap == IntPtr.Zero || snap == new IntPtr(-1)) yield break;
        try
        {
            var e = new PROCESSENTRY32W { dwSize = (uint)Marshal.SizeOf<PROCESSENTRY32W>() };
            if (Process32FirstW(snap, ref e))
                do parents[(int)e.th32ProcessID] = ((int)e.th32ParentProcessID, e.szExeFile); while (Process32NextW(snap, ref e));
        }
        finally { CloseHandle(snap); }
        var pid = Environment.ProcessId;
        for (var hops = 0; hops < 24 && parents.TryGetValue(pid, out var p); hops++)
        {
            if (p.Parent == pid || p.Parent == 0) yield break;
            pid = p.Parent;
            if (parents.TryGetValue(pid, out var up)) yield return up.Exe;
        }
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct PROCESSENTRY32W
    {
        public uint dwSize, cntUsage, th32ProcessID; public IntPtr th32DefaultHeapID; public uint th32ModuleID, cntThreads, th32ParentProcessID; public int pcPriClassBase; public uint dwFlags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string szExeFile;
    }
    [DllImport("kernel32.dll", SetLastError = true)] static extern IntPtr CreateToolhelp32Snapshot(uint flags, uint pid);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool Process32FirstW(IntPtr snap, ref PROCESSENTRY32W e);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool Process32NextW(IntPtr snap, ref PROCESSENTRY32W e);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
}
