using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using Microsoft.Win32;
using Search.Core;

namespace Search.App;

/// <summary>
/// Small habits from Search 1.0.25–1.0.29 and Zen: close the tabs above or below, keep a window on top,
/// bookmark every tab at once, export History, and open a link or a tab in another installed browser.
/// </summary>
public partial class MainWindow
{
    // MARK: - close above / below (Search 1.0.25)

    /// <summary>The tabs (not pins) before or after this one in the column, top to bottom.</summary>
    List<Tab> TabsBeside(Tab t, bool above)
    {
        var i = tabs.IndexOf(t);
        if (i < 0) return [];
        return (above ? tabs.Take(i) : tabs.Skip(i + 1)).ToList();
    }

    void CloseBeside(Tab t, bool above)
    {
        var gone = TabsBeside(t, above);
        App.Trace($"close {(above ? "above" : "below")} {gone.Count} tab(s)");
        foreach (var o in gone) Close(o);
    }

    // MARK: - keep window on top (Search 1.0.25)

    const int OnTopId = 0x1F30;

    void ToggleOnTop()
    {
        Topmost = !Topmost;
        var menu = GetSystemMenu(new WindowInteropHelper(this).Handle, false);
        CheckMenuItem(menu, OnTopId, Topmost ? 0x8u : 0x0u);
        App.Trace($"window on top {(Topmost ? "on" : "off")}");
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern uint CheckMenuItem(IntPtr menu, int id, uint flags);

    // MARK: - bookmark all tabs (Search 1.0.27)

    /// <summary>Every regular web page in the space, in column order, into a new bookmarks folder you name.</summary>
    void BookmarkAllTabs()
    {
        var pages = Ordered().Where(t => !t.IsBlank && !t.IsInternal && t.Url.StartsWith("http", StringComparison.OrdinalIgnoreCase)).ToList();
        if (pages.Count == 0) return;
        var name = Ask("Bookmark All Tabs", $"Save {pages.Count} tab{(pages.Count == 1 ? "" : "s")} in a new folder named:", $"{space.Name} tabs, {DateTime.Now:d MMM}");
        if (name is null) return;
        var folder = Marks.AddFolder(name);
        var added = Marks.AddAll(pages.Select(t => (t.Url, t.Label)), folder.Id);
        App.Trace($"bookmarked {added} tab(s) in {folder.Name}");
    }

    /// <summary>A one-line question in a small window of its own; null when cancelled.</summary>
    string? Ask(string title, string question, string answer)
    {
        var box = new TextBox { Text = answer, FontSize = 13, Padding = new Thickness(6, 4, 6, 4), Margin = new Thickness(0, 8, 0, 12) };
        box.SetResourceReference(Control.ForegroundProperty, "Ink");
        box.SetResourceReference(Control.BackgroundProperty, "Ground");
        box.SetResourceReference(Control.BorderBrushProperty, "Hairline");
        box.SetResourceReference(TextBox.CaretBrushProperty, "Ink");
        var label = new TextBlock { Text = question, FontSize = 13, TextWrapping = TextWrapping.Wrap };
        label.SetResourceReference(TextBlock.ForegroundProperty, "Ink");
        var ok = new Button { Content = "Save", IsDefault = true, MinWidth = 80, Height = 28, Margin = new Thickness(8, 0, 0, 0) };
        var cancel = new Button { Content = "Cancel", IsCancel = true, MinWidth = 80, Height = 28 };
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Children = { cancel, ok } };
        var dialog = new Window
        {
            Title = title, Owner = this, Width = 380, SizeToContent = SizeToContent.Height, ResizeMode = ResizeMode.NoResize,
            WindowStartupLocation = WindowStartupLocation.CenterOwner, ShowInTaskbar = false,
            Content = new StackPanel { Margin = new Thickness(16), Children = { label, box, buttons } },
        };
        dialog.SetResourceReference(BackgroundProperty, "Frame");
        AutomationPropertiesName(box, "Answer");
        ok.Click += (_, _) => dialog.DialogResult = true;
        dialog.Loaded += (_, _) => { box.Focus(); box.SelectAll(); };
        return dialog.ShowDialog() == true && !string.IsNullOrWhiteSpace(box.Text) ? box.Text.Trim() : null;
    }

    static void AutomationPropertiesName(DependencyObject o, string name) => System.Windows.Automation.AutomationProperties.SetName(o, name);

    /// <summary>A question with buttons of its own, in a small window; the index of the one pressed, or -1.</summary>
    int Choose(string title, string question, params string[] buttons)
    {
        var label = new TextBlock { Text = question, FontSize = 13, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 16) };
        label.SetResourceReference(TextBlock.ForegroundProperty, "Ink");
        var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        var dialog = new Window
        {
            Title = title, Owner = this, Width = 420, SizeToContent = SizeToContent.Height, ResizeMode = ResizeMode.NoResize,
            WindowStartupLocation = WindowStartupLocation.CenterOwner, ShowInTaskbar = false,
            Content = new StackPanel { Margin = new Thickness(16), Children = { label, row } },
        };
        dialog.SetResourceReference(BackgroundProperty, "Frame");
        var picked = -1;
        for (var i = 0; i < buttons.Length; i++)
        {
            var index = i;
            var b = new Button { Content = buttons[i], MinWidth = 90, Height = 28, Padding = new Thickness(10, 0, 10, 0), Margin = new Thickness(8, 0, 0, 0), IsDefault = i == 0, IsCancel = i == buttons.Length - 1 };
            b.Click += (_, _) => { picked = index; dialog.Close(); };
            row.Children.Add(b);
        }
        dialog.ShowDialog();
        return picked;
    }

    // MARK: - a file downloaded twice (Search, Unreleased: on by default)

    /// <summary>
    /// A link to a file that is still coming in doesn't start a second copy: the downloads card shows the one on its way.
    /// One already downloaded, still where it was saved, asks first: Download Again, Show in Folder, or Cancel.
    /// Plain links only (GET); a form can answer with another file under the same address.
    /// </summary>
    bool TwiceAsked(object? sender, Microsoft.Web.WebView2.Core.CoreWebView2DownloadStartingEventArgs e)
    {
        var url = e.DownloadOperation.Uri;
        if (string.IsNullOrEmpty(url) || url.StartsWith("blob:", StringComparison.OrdinalIgnoreCase) || url.StartsWith("data:", StringComparison.OrdinalIgnoreCase)) return false;
        if (Shared.Downloads.Items.FirstOrDefault(i => i.InProgress && i.Url == url) is { } coming)
        {
            e.Cancel = true;
            App.Trace($"download already coming in: {coming.Name}");
            ShowDownloadsCard();
            return true;
        }
        if (Shared.Downloads.Items.FirstOrDefault(i => i.State == DownloadState.Done && i.Url == url && i.Exists) is not { } had) return false;
        var deferral = e.GetDeferral();
        Dispatcher.BeginInvoke(() =>
        {
            try
            {
                App.Trace($"download again asked: {had.Name}");
                var pick = Choose("Download again?", $"You already downloaded “{had.Name}” on {had.Started:d MMM} and it's still in your Downloads folder. Download it again?",
                    "Download Again", "Show in Folder", "Cancel");
                App.Trace($"download again answer: {pick}");
                if (pick == 0)
                {
                    var path = Downloads.UniquePath(Shared.Prefs.EffectiveDownloadFolder, Path.GetFileName(e.ResultFilePath));
                    e.ResultFilePath = path;
                    var op = e.DownloadOperation;
                    Shared.Downloads.Begin(op, path);
                    var from = op.Uri;
                    op.StateChanged += (_, _) => { if (op.State == Microsoft.Web.WebView2.Core.CoreWebView2DownloadState.Completed) Dispatcher.BeginInvoke(() => KeepFile(path, from)); };
                    ShowDownloadsCard();
                }
                else
                {
                    e.Cancel = true;
                    if (pick == 1) DoDownload("show", had);
                }
            }
            finally { deferral.Complete(); }
        });
        return true;
    }

    void ShowDownloadsCard()
    {
        DownloadsPopup.PlacementTarget = TopLayout ? TopLibraryDoor : LibraryDoor;
        DownloadsPopup.Placement = TopLayout ? System.Windows.Controls.Primitives.PlacementMode.Bottom : System.Windows.Controls.Primitives.PlacementMode.Top;
        DownloadsPopup.IsOpen = true;
    }

    // MARK: - export history (Search 1.0.27)

    /// <summary>Where a file is saved: the save dialog, or the test run's own path.</summary>
    string? SaveTo(string title, string fileName, string filter)
    {
        if (Environment.GetEnvironmentVariable("SEARCH_TEST_SAVE_DIR") is { Length: > 0 } dir) return Path.Combine(dir, fileName);
        var dialog = new SaveFileDialog { Title = title, FileName = fileName, Filter = filter, AddExtension = true };
        return dialog.ShowDialog(this) == true ? dialog.FileName : null;
    }

    /// <summary>Every page in this profile's History: CSV (opens in Excel) or JSON, newest first.</summary>
    void ExportHistory()
    {
        var path = SaveTo("Export History", $"Search history {DateTime.Now:yyyy-MM-dd}.csv", "CSV (opens in Excel)|*.csv|JSON|*.json");
        if (path is null) return;
        var visits = history.All.OrderByDescending(v => v.Last).ToList();
        try
        {
            if (path.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
                File.WriteAllText(path, JsonSerializer.Serialize(visits.Select(v => new { url = v.Url, title = v.Title, visits = v.Count, last = v.Last.ToUniversalTime().ToString("o") }), new JsonSerializerOptions { WriteIndented = true }));
            else
            {
                static string Cell(string s) => "\"" + s.Replace("\"", "\"\"") + "\"";
                var csv = new StringBuilder("Title,Address,Visits,Last visited\r\n");
                foreach (var v in visits) csv.Append(Cell(v.Title)).Append(',').Append(Cell(v.Url)).Append(',').Append(v.Count).Append(',').Append(Cell(v.Last.ToLocalTime().ToString("yyyy-MM-dd HH:mm"))).Append("\r\n");
                File.WriteAllText(path, csv.ToString(), new UTF8Encoding(true));
            }
            App.Trace($"history exported: {visits.Count} page(s) to {Path.GetFileName(path)}");
        }
        catch (Exception e) { App.Log(e); MessageBox.Show(this, "Search couldn't save the file: " + e.Message, "Search", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }

    // MARK: - open in another browser (Search, Unreleased)

    public sealed record OtherBrowser(string Name, string Command);

    static List<OtherBrowser>? otherBrowsers;

    /// <summary>The browsers Windows knows are installed (Settings › Default apps lists the same), Search itself left out.</summary>
    static List<OtherBrowser> OtherBrowsers()
    {
        if (otherBrowsers is not null) return otherBrowsers;
        var found = new Dictionary<string, OtherBrowser>(StringComparer.OrdinalIgnoreCase);
        var self = Environment.ProcessPath ?? "";
        foreach (var root in new[] { Registry.CurrentUser, Registry.LocalMachine })
        {
            try
            {
                using var clients = root.OpenSubKey(@"SOFTWARE\Clients\StartMenuInternet");
                foreach (var key in clients?.GetSubKeyNames() ?? [])
                {
                    using var k = clients!.OpenSubKey(key);
                    var name = k?.GetValue(null) as string ?? key;
                    var command = k?.OpenSubKey(@"shell\open\command")?.GetValue(null) as string;
                    if (string.IsNullOrWhiteSpace(command) || found.ContainsKey(name)) continue;
                    var exe = ExeOf(command);
                    if (!File.Exists(exe) || string.Equals(Path.GetFullPath(exe), self, StringComparison.OrdinalIgnoreCase)) continue;
                    found[name] = new OtherBrowser(name, exe);
                }
            }
            catch (Exception e) { App.Log(e); }
        }
        return otherBrowsers = found.Values.OrderBy(b => b.Name).ToList();
    }

    static string ExeOf(string command)
    {
        command = command.Trim();
        if (command.StartsWith('"')) { var end = command.IndexOf('"', 1); return end > 0 ? command[1..end] : command.Trim('"'); }
        var exe = command.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
        return exe > 0 ? command[..(exe + 4)] : command;
    }

    void OpenElsewhere(OtherBrowser b, string url)
    {
        try { Process.Start(new ProcessStartInfo(b.Command) { ArgumentList = { url }, UseShellExecute = false }); App.Trace($"opened in {b.Name}"); }
        catch (Exception e) { App.Log(e); }
    }

    /// <summary>"Open in Another Browser" with one line per installed browser; null when there is none.</summary>
    MenuItem? OpenElsewhereMenu(string url)
    {
        var all = OtherBrowsers();
        if (all.Count == 0) return null;
        var menu = new MenuItem { Header = "Open in Another Browser" };
        foreach (var b in all) { var it = new MenuItem { Header = b.Name }; it.Click += (_, _) => OpenElsewhere(b, url); menu.Items.Add(it); }
        return menu;
    }

    /// <summary>The page's own right-click menu: on a link, the same "Open Link in Another Browser" lines.</summary>
    void AddElsewhereToPageMenu(Microsoft.Web.WebView2.Core.CoreWebView2 core, Microsoft.Web.WebView2.Core.CoreWebView2ContextMenuRequestedEventArgs e)
    {
        if (!e.ContextMenuTarget.HasLinkUri || OtherBrowsers() is not { Count: > 0 } all) return;
        var link = e.ContextMenuTarget.LinkUri;
        var items = e.MenuItems;
        // After "Open link in new window", where browsers keep their other "open" lines.
        var at = 0;
        for (var i = 0; i < items.Count; i++) if (items[i].Name.StartsWith("openLink", StringComparison.OrdinalIgnoreCase)) at = i + 1;
        foreach (var b in all.AsEnumerable().Reverse())
        {
            var item = core.Environment.CreateContextMenuItem($"Open link in {b.Name}", null, Microsoft.Web.WebView2.Core.CoreWebView2ContextMenuItemKind.Command);
            item.CustomItemSelected += (_, _) => Dispatcher.BeginInvoke(() => OpenElsewhere(b, link));
            items.Insert(at, item);
        }
    }
}
