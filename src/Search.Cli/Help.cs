namespace Search.Cli;

static class Help
{
    public const string Text = """
search-cli: drive the running Search from a terminal (for coding agents and scripts)

An agent's loop: `snapshot -i` once, then act with the refs it printed (@e1, @e2…). Each action
prints what it changed (+ new, ~ changed, - gone, or the new page), so another snapshot is rarely needed.
Agents: run `search-cli skill` once for the full guide, unless a search-cli skill is already loaded.

Search must be running with Settings › General › Let agents control Search turned on.

Pages
  open <url> [--new]             Open a page: in this session's tab, or a new tab the first time
  back | forward | reload
  snapshot [-i] [-s <css>] [-d N] [--full] [--max-output N]
                                 The page as roles, names and refs; -i only what can be clicked or typed in
  click <sel> | dblclick <sel>   A real mouse click at the element's centre
  fill <sel> <text>              Replace what a field holds; type <sel> <text> adds to it
  press <key> [sel]              Enter, Tab, Escape, Control+a, Shift+ArrowDown…
  select <sel> <value>…          Choose in a <select> by value or label
  check <sel> | uncheck <sel>
  hover <sel>
  scroll [up|down|left|right] [px] [-s <sel>]    scrollintoview <sel>
  get text|html|value|attr|box|count|title|url [sel] [attribute]
  is visible|enabled|checked|focused <sel>
  read [-s <css>] [--max N]      The page's readable text
  wait <ms> | <sel> | --text <t> | --url <pattern> | --load | --gone <sel>   [--timeout ms]
  eval <js> | eval --stdin       Run JavaScript in the page; prints the value
  screenshot [file.png] [--full] [-s <sel>]
  batch [--bail]                 Commands from stdin, one a line (a heredoc), in one call

Tabs and Search
  tabs                           Every tab, with ids (t-…), positions and which one is active
  tab <n|id>                     Work in that tab from now on (and bring it forward)
  tab new [url] | tab close [n|id] | tab active
  windows
  close                          End this session: close the tabs it opened
  history [--days N] [--limit N]
  status                         Is Search running, and is agent control on?

Selectors: @e12 (a ref from snapshot), CSS, text=Sign in, text="Exact", role=button[name="Save"],
label=Email, placeholder=Search, testid=submit, xpath=//a, and `>> nth=2` after any of them.

Global flags (anywhere before the command's own words)
  --json                         {"success","data","error","code"} on stdout
  --session <name>               Separate sessions keep separate tabs (default: default)
  --tab <n|id>                   Act on that tab for this one command
  --timeout <seconds>            Up to 600 (default 120)
  --no-changes                   (on an action) don't report what changed

Other
  skill                          Print the agent guide (SKILL.md) that matches this version
  skills install --target claude-code|codex|cursor|opencode|general [--project] [--replace]
  --version | --help | <command> --help

Exit status: 0 done, 1 the command failed, 2 Search can't be reached or the command line is wrong.
Search's own pages (Settings, Passwords, History…) are never read or driven from here.

""";

    static readonly Dictionary<string, string> Commands = new()
    {
        ["snapshot"] = "snapshot [-i] [-s <css>] [-d N] [--full] [--max-output N]\n  -i: only what can be clicked or typed in, one line each with its ref.\n  -s: only inside one element. -d: only N levels deep. Output stops near 12,000 characters unless --full.\n",
        ["click"] = "click <selector or @ref> [--button left|right|middle] [--no-changes]\n  Scrolls the element into view and clicks its centre with a real mouse event; says what changed.\n",
        ["fill"] = "fill <selector or @ref> <text>\n  Focuses the field, selects what it holds and types the text in its place. Text that starts with - goes after --.\n",
        ["type"] = "type <selector or @ref> <text>\n  Types at the end of what the field holds.\n",
        ["press"] = "press <key> [selector]\n  Keys: Enter, Tab, Escape, Backspace, Delete, Space, arrows, Home, End, PageUp, PageDown, F1–F24, one character;\n  with Control+, Alt+, Shift+, Meta+ (Control+a, Shift+Tab). With a selector, focuses it first.\n",
        ["wait"] = "wait <ms> | <selector> | --text <text> | --url <pattern with *> | --load | --gone <selector>  [--timeout ms]\n",
        ["batch"] = "batch [--bail]\n  Reads commands from stdin, one a line (shell quoting, or a JSON array of words); # comments and blank lines skipped.\n  --bail stops at the first failure. Example:\n    search-cli batch <<'EOF'\n    fill @e3 \"Ana Ruiz\"\n    click @e7\n    EOF\n",
        ["screenshot"] = "screenshot [file.png] [--full] [-s <selector>]\n  Saves a PNG (relative paths are from where you run it; default: Search's Screenshots folder) and prints its path.\n",
        ["open"] = "open <url or words> [--new]\n  The session's first open makes a tab of its own; later ones reuse it. --new always makes a new one.\n",
        ["eval"] = "eval <javascript> | eval --stdin\n  Runs in the page (top-level await works) and prints the value as text or JSON.\n",
    };

    public static string For(string cmd) =>
        Commands.TryGetValue(cmd, out var h) ? h : $"{cmd}: see search-cli --help for its line (flags: as listed there)\n";
}
