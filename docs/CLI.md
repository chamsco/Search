# search-cli

`search-cli` drives the running Search from a terminal, so a coding agent (Claude Code, Codex, Cursor…) can
use the browser you already have open: your tabs, your sign-ins. It follows the shape of
[agent-browser](https://github.com/vercel-labs/agent-browser) and Ardia's `ardia browse`: `snapshot -i` gives
refs (`@e3`), actions take refs, and every action says what it changed.

Run `search-cli --help` for every command, and `search-cli skill` for the guide an agent reads
(`src/Search.Cli/skill/SKILL.md`). `search-cli skills install --target claude-code` puts that guide in
`~/.claude/skills/search-cli` (also `codex`, `cursor`, `opencode`, `general`; `--project` for this folder).

## Turning it on

Off by default. **Settings › General › Let agents control Search** turns it on. While a command drives a page, a
pill over the bottom of the page says who is driving ("Claude Code is controlling Search") with **Stop**, which
turns the setting off at once. The pill is a window of Search's own, so a page can't draw over it or fake it.

The installer puts Search's folder on your PATH, so `search-cli` works in any new terminal. The portable zip has
it next to `Search.exe`.

## How it works

```
agent ─ search-cli.exe ──(named pipe, this Windows account only)──▶ Search.exe ──(DevTools calls)──▶ the page
```

- **Transport.** One JSON line each way over `\\.\pipe\Search.Control.<id>`, where `<id>` is the data folder
  hashed (as the single-instance mutex is). The pipe's ACL allows only the current user and denies network
  logons; the client connects with `CurrentUserOnly`, so it never talks to a pipe another account made. No port
  is opened. Shapes: `ControlRequest` / `ControlReply` in `src/Search.Core/Control/ControlWire.cs`, protocol 1.
- **Commands run one at a time** on the UI thread (`src/Search.App/AgentControl.cs`), each with a time limit
  (120 s, `--timeout` up to 600 s).
- **Pages** are read by a script installed on demand (`src/Search.App/AgentScript.js`) through `Runtime.evaluate`,
  under a key that changes every run. Clicks, keys and text go through `Input.dispatchMouseEvent`,
  `Input.dispatchKeyEvent` and `Input.insertText`, so the page gets the same trusted events a person makes.
  Screenshots are `Page.captureScreenshot`.
- **Refs** are numbers that keep rising per tab, across pages: a ref names one element for as long as its page
  lives and never moves to another. `stale_ref` = that element left; `vocab_superseded` = the page itself changed;
  `unknown_ref` = no snapshot gave it.
- **Changes after actions.** `click`, `fill`, `type`, `press`, `select`, `check` compare the page's interactive
  view before and after, by ref (`+` new, `~` changed with what it was, `-` gone), or report the new page (address,
  title, controls, start of its text) when the action navigated. After the action Search waits for a navigation to
  finish and for the page to stop changing for 200 ms (at most 1.5 s).
- **Sessions.** `--session <name>` (default `default`) keeps which tab a session works in and which tabs it
  opened. The first `open` makes a tab of its own, so an agent never takes over the page you are reading; `close`
  closes what it opened. Sessions live in the running app and end when it quits.
- **The tab an agent drives comes to the front of its window**: a hidden WebView2 page stops drawing, and
  can't be clicked or captured. Reading tabs (`tabs`, `windows`, `history`) never moves anything.

## What agents can't do

- Read or drive Search's own pages (Settings, Passwords, History, Downloads…) or `edge://` pages: `policy_refused`.
- Turn agent control on. Only the switch in Settings does that.

## Exit status and errors

0 done, 1 the command failed, 2 Search can't be reached or the command line is wrong. With `--json` the answer is
one object, `{"success", "data", "error", "code"}`. Codes: `control_off`, `unreachable`, `usage_error`,
`bad_value`, `not_found`, `stale_ref`, `vocab_superseded`, `unknown_ref`, `disabled`, `not_visible`, `timeout`,
`command_timeout`, `policy_refused`, `tab_not_found`, `tab_not_ready`, `blank_tab`, `page_error`,
`engine_error`, `session_busy`, `batch_failed`, `version_mismatch`.

## Not in this first version (compared with ardia browse)

Background tabs for agents, humanized input, network capture, HAR, site notes, saved flows, the WebMCP site tools,
userscripts, `events`/`on` hooks, themes and config editing. Each can be added on the same pipe.
