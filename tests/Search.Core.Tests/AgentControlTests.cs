using System.IO.Pipes;
using System.Text;
using System.Text.Json;
using Search.Core;
using Xunit;

namespace Search.Core.Tests;

/// <summary>search-cli's pieces that need no browser: words, keys, snapshot lines, change reports, and the pipe.</summary>
[Collection("NoParallel")]
public class AgentControlTests
{
    [Theory]
    [InlineData("fill @e3 \"Ana Ruiz\"", new[] { "fill", "@e3", "Ana Ruiz" })]
    [InlineData("fill #q 'it''s'", new[] { "fill", "#q", "its" })]
    [InlineData("type @e1 \"say \\\"hi\\\"\"", new[] { "type", "@e1", "say \"hi\"" })]
    [InlineData("click text=Sign\\ in", new[] { "click", "text=Sign in" })]
    [InlineData("[\"fill\",\"#a\",\"x y\"]", new[] { "fill", "#a", "x y" })]
    [InlineData("  click   @e2  ", new[] { "click", "@e2" })]
    public void BatchLinesSplitLikeAShell(string line, string[] words) => Assert.Equal(words, Words.Split(line));

    [Fact]
    public void BatchSkipsCommentsAndBlankLines()
    {
        var lines = Words.Lines("# a form\nfill @e1 a\n\n  # more\r\nclick @e2\r\n");
        Assert.Equal(2, lines.Count);
        Assert.Equal(["click", "@e2"], lines[1]);
    }

    [Fact]
    public void AnUnclosedQuoteIsAUsageError() =>
        Assert.Equal("usage_error", Assert.Throws<ControlException>(() => Words.Split("fill @e1 \"oops")).Code);

    [Theory]
    [InlineData("Enter", "Enter", "Enter", 13, "\r", 0)]
    [InlineData("Tab", "Tab", "Tab", 9, null, 0)]
    [InlineData("Control+a", "a", "KeyA", 65, null, KeyChord.Control)]
    [InlineData("Shift+Tab", "Tab", "Tab", 9, null, KeyChord.Shift)]
    [InlineData("Shift+a", "A", "KeyA", 65, "A", KeyChord.Shift)]
    [InlineData("ctrl+shift+ArrowDown", "ArrowDown", "ArrowDown", 40, null, KeyChord.Control | KeyChord.Shift)]
    [InlineData("F5", "F5", "F5", 116, null, 0)]
    [InlineData("7", "7", "Digit7", 55, "7", 0)]
    [InlineData("Control++", "+", "Equal", 187, null, KeyChord.Control)]
    [InlineData("Space", " ", "Space", 32, " ", 0)]
    public void KeysReadAsDevToolsWantsThem(string chord, string key, string code, int vk, string? text, int mods)
    {
        var k = KeyChord.Parse(chord)!;
        Assert.Equal((key, code, vk, text, mods), (k.Key, k.Code, k.KeyCode, k.Text, k.Modifiers));
    }

    [Theory]
    [InlineData("Hyper+a")]
    [InlineData("Enterr")]
    [InlineData("")]
    public void UnknownKeysAreRefused(string chord) => Assert.Null(KeyChord.Parse(chord));

    static SnapNode N(int? r, string role, string name, string? value = null, params string[] states) =>
        new() { Ref = r, Role = role, Name = name, Value = value, States = [.. states] };

    [Fact]
    public void LinesReadLikeAgentBrowser()
    {
        Assert.Equal("- button \"Save\" [ref=e4]", AgentSnapshot.Line(N(4, "button", "Save")));
        Assert.Equal("- textbox \"Email\" [required, ref=e7]: ana@example.com", AgentSnapshot.Line(N(7, "textbox", "Email", "ana@example.com", "required")));
        Assert.Equal("  - heading \"Inbox\" [level=1]", AgentSnapshot.Line(new SnapNode { Role = "heading", Name = "Inbox", States = ["level=1"], Depth = 1 }));
        Assert.Equal("- paragraph: Hello", AgentSnapshot.Line(new SnapNode { Role = "paragraph", Text = "Hello" }));
        Assert.Equal("- link \"a \\\"b\\\"\" [ref=e1]", AgentSnapshot.Line(N(1, "link", "a \"b\"")));
        Assert.EndsWith("…\" [ref=e2]", AgentSnapshot.Line(N(2, "link", new string('x', 150))));
    }

    [Fact]
    public void ChangesAreComparedByRef()
    {
        List<SnapNode> before = [N(1, "textbox", "Title"), N(2, "button", "Add"), N(3, "checkbox", "Done"), N(4, "link", "Old")];
        List<SnapNode> after = [N(1, "textbox", "Title", "Milk"), N(2, "button", "Add"), N(3, "checkbox", "Done", null, "checked"), N(5, "button", "Delete Milk")];
        var c = AgentSnapshot.Changes(before, after);
        Assert.Equal([
            "~ textbox \"Title\" [ref=e1]: Milk (was: textbox \"Title\")",
            "~ checkbox \"Done\" [checked, ref=e3] (was: checkbox \"Done\")",
            "+ button \"Delete Milk\" [ref=e5]",
            "- link \"Old\" [ref=e4]",
        ], c);
    }

    [Fact]
    public void ManyRemovalsAreOneLineAndLongReportsStop()
    {
        var before = Enumerable.Range(1, 60).Select(i => N(i, "option", "o" + i)).ToList();
        var removed = AgentSnapshot.Changes(before, []);
        Assert.Single(removed);
        Assert.StartsWith("- 60 removed: e1 e2", removed[0]);
        var added = AgentSnapshot.Changes([], before);
        Assert.Equal(41, added.Count);
        Assert.StartsWith("… 20 more changes", added[^1]);
    }

    [Fact]
    public void PageTextCantDriveTheTerminal()
    {
        Assert.Equal("a\\u001b]52;c;x\\u0007b\nc\td", AgentSnapshot.Inert("a\u001b]52;c;x\u0007b\nc\td"));
        Assert.Equal("é 中 🙂", AgentSnapshot.Inert("é 中 🙂"));
        Assert.Equal("\\u009b", AgentSnapshot.Inert("\u009b"));
    }

    [Fact]
    public void CredentialsInAddressesAreHidden()
    {
        Assert.Equal("https://x.test/cb?code=…&state=…&page=2#top", AgentSnapshot.Redact("https://x.test/cb?code=abc&state=xyz&page=2#top"));
        Assert.Equal("https://x.test/", AgentSnapshot.Redact("https://x.test/"));
    }

    [Fact]
    public void TheCallerIsTheNearestAgentElseTheApp()
    {
        Assert.Equal("Claude Code", Callers.Name(["cmd.exe", "bash.exe", "claude.exe", "Code.exe", "explorer.exe"]));
        Assert.Equal("Codex", Callers.Name(["pwsh.exe", "codex.exe", "WindowsTerminal.exe"]));
        Assert.Equal("VS Code", Callers.Name(["pwsh.exe", "Code.exe"]));
        Assert.Null(Callers.Name(["pwsh.exe", "explorer.exe"]));
        Assert.Equal("Claude Code is controlling Search", Callers.Pill("Claude Code"));
        Assert.Equal("The search-cli command is controlling Search", Callers.Pill(null));
        Assert.Equal("Evilname is controlling Search", Callers.Pill("Evil\u001bname"));
    }

    [Fact]
    public void ThePipeIsNamedAfterTheDataFolder()
    {
        Store.Root = Path.Combine(Path.GetTempPath(), "search-ac-" + Guid.NewGuid().ToString("N")[..8]);
        var a = ControlWire.PipeName();
        Store.Root = Path.Combine(Path.GetTempPath(), "search-ac-" + Guid.NewGuid().ToString("N")[..8]);
        Assert.NotEqual(a, ControlWire.PipeName());
        Assert.StartsWith("Search.Control.", a);
    }

    // MARK: - search-cli against a stand-in for Search

    static (int Exit, string Out, string Err, ControlRequest? Seen) RunCli(Func<ControlRequest, ControlReply>? answer, params string[] args)
    {
        Store.Root = Path.Combine(Path.GetTempPath(), "search-ac-" + Guid.NewGuid().ToString("N")[..8]);
        ControlRequest? seen = null;
        Task? server = null;
        if (answer is not null)
        {
            var pipe = new NamedPipeServerStream(ControlWire.PipeName(), PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
            server = Task.Run(async () =>
            {
                await using var _ = pipe;
                await pipe.WaitForConnectionAsync();
                var reader = new StreamReader(pipe, new UTF8Encoding(false), false, 4096, leaveOpen: true);
                seen = JsonSerializer.Deserialize<ControlRequest>((await reader.ReadLineAsync())!, ControlWire.Json);
                var bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(answer(seen!), ControlWire.Json) + "\n");
                await pipe.WriteAsync(bytes);
                await pipe.FlushAsync();
            });
        }
        var oldOut = Console.Out; var oldErr = Console.Error;
        var o = new StringWriter(); var e = new StringWriter();
        Console.SetOut(o); Console.SetError(e);
        int exit;
        try { exit = Search.Cli.Program.Main(["--data-dir", Store.Root, .. args]); }
        finally { Console.SetOut(oldOut); Console.SetError(oldErr); }
        server?.Wait(5000);
        return (exit, o.ToString(), e.ToString(), seen);
    }

    [Fact]
    public void TheCliSendsTheCommandAndPrintsTheAnswer()
    {
        var (exit, outText, _, seen) = RunCli(r => ControlReply.Ok("✓ clicked button \"Save\"\u001b[2J", new { ok = 1 }), "--session", "work", "click", "@e4", "--tab", "2");
        Assert.Equal(0, exit);
        Assert.Equal(["click", "@e4"], seen!.Argv);
        Assert.Equal("work", seen.Session);
        Assert.Equal("2", seen.Tab);
        Assert.Equal(ControlWire.Version, seen.V);
        Assert.Contains("✓ clicked button \"Save\"\\u001b[2J", outText);
    }

    [Fact]
    public void JsonModeGivesOneObjectAndAFailureExitsOne()
    {
        var (exit, outText, _, _) = RunCli(r => ControlReply.Fail("stale_ref", "@e4 is gone"), "--json", "click", "@e4");
        Assert.Equal(1, exit);
        using var doc = JsonDocument.Parse(outText);
        Assert.False(doc.RootElement.GetProperty("success").GetBoolean());
        Assert.Equal("stale_ref", doc.RootElement.GetProperty("code").GetString());
    }

    [Fact]
    public void NoSearchRunningExitsTwo()
    {
        var (exit, _, err, _) = RunCli(null, "snapshot", "-i");
        Assert.Equal(2, exit);
        Assert.Contains("unreachable", err);
    }

    [Fact]
    public void TheSkillShipsInsideTheCommand()
    {
        var (exit, outText, _, _) = RunCli(null, "skill");
        Assert.Equal(0, exit);
        Assert.StartsWith("---\nname: search-cli", outText.ReplaceLineEndings("\n"));
        Assert.Contains("snapshot -i", outText);
    }
}
