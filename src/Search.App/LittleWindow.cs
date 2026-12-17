using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shell;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using Search.Core;

namespace Search.App;

/// <summary>
/// A little window (Little Arc): one page in a small window of its own, for a link from another app or a quick look
/// from anywhere (Ctrl+Alt+L). A thin bar: back, the address in a pill (click to change it), Open in a space with a
/// caret to choose which, and close. The page goes into the space's row as it is, nothing reloaded.
/// </summary>
public sealed class LittleWindow : Window
{
    public WebView2 View { get; private set; } = new() { DefaultBackgroundColor = System.Drawing.Color.White, Visibility = Visibility.Hidden };
    /// <summary>The space whose store (sign-ins, cookies) this page runs in, and where it goes by default.</summary>
    public Space Home { get; }
    public DateTime LastUsed { get; private set; } = DateTime.UtcNow;
    public string Address => View.CoreWebView2?.Source is { Length: > 0 } s && s != "about:blank" ? s : shownUrl;
    public string PageTitle => View.CoreWebView2?.DocumentTitle ?? "";

    readonly Button back = Glyph("\uE72B", "Back", "LittleBack");
    readonly TextBox field = new() { BorderThickness = new Thickness(0), Background = Brushes.Transparent, VerticalContentAlignment = VerticalAlignment.Center, FontSize = 12.5, Padding = new Thickness(10, 0, 10, 0) };
    readonly Border pill = new() { CornerRadius = new CornerRadius(8), Height = 28, Margin = new Thickness(4, 0, 6, 0) };
    readonly Button openIn = new() { Padding = new Thickness(10, 3, 8, 3), BorderThickness = new Thickness(0), Background = Brushes.Transparent, Cursor = Cursors.Hand, FontSize = 12, VerticalAlignment = VerticalAlignment.Center };
    readonly Button caret = Glyph("\uE70D", "Choose a space", "LittleSpaces", 10);
    readonly Button shut = Glyph("\uE711", "Close little window", "LittleClose");
    readonly TextBlock hint = new() { Text = "Type an address or search, then Enter", HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, FontSize = 13 };
    readonly Grid body = new();
    readonly DispatcherTimer sizeSaved = new() { Interval = TimeSpan.FromMilliseconds(700) };
    readonly List<Action> unhook = [];
    string shownUrl = "";
    bool placed;

    /// <summary>Asks to go into a space's row; the caret's menu gives the space, the button the most recent one.</summary>
    public event Action<LittleWindow, Space?>? OpenInAsked;
    /// <summary>A link in the page asks for a window of its own: another little window, so window.opener works.</summary>
    public Func<LittleWindow, Task<LittleWindow?>>? NewWindowAsked;

    public LittleWindow(Space home)
    {
        Home = home;
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.CanResize;
        ShowInTaskbar = true;
        ShowActivated = true;
        Title = "Little window - Search";
        MinWidth = 320; MinHeight = 260;
        WindowChrome.SetWindowChrome(this, new WindowChrome { CaptionHeight = 40, ResizeBorderThickness = new Thickness(5), GlassFrameThickness = new Thickness(0), CornerRadius = new CornerRadius(0), UseAeroCaptionButtons = false });
        SetResourceReference(BackgroundProperty, "Ground");
        System.Windows.Automation.AutomationProperties.SetAutomationId(this, "LittleWindow");

        // The bar.
        var bar = new Grid { Height = 40 };
        bar.SetResourceReference(Panel.BackgroundProperty, "Wash");
        bar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        bar.ColumnDefinitions.Add(new ColumnDefinition());
        bar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        bar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        bar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        back.Margin = new Thickness(6, 0, 0, 0);
        back.IsEnabled = false;
        back.Click += (_, _) => GoBack();
        bar.Children.Add(back);

        pill.SetResourceReference(Border.BackgroundProperty, "Ground");
        pill.SetResourceReference(Border.BorderBrushProperty, "Hairline");
        pill.BorderThickness = new Thickness(1);
        field.SetResourceReference(Control.ForegroundProperty, "Ink");
        field.SetResourceReference(TextBoxBase.CaretBrushProperty, "Ink");
        System.Windows.Automation.AutomationProperties.SetName(field, "Little window address");
        System.Windows.Automation.AutomationProperties.SetAutomationId(field, "LittleAddress");
        WindowChrome.SetIsHitTestVisibleInChrome(field, true);
        pill.Child = field;
        Grid.SetColumn(pill, 1); bar.Children.Add(pill);
        field.GotKeyboardFocus += (_, _) => { field.Text = shownUrl; Dispatcher.BeginInvoke(field.SelectAll, DispatcherPriority.Input); };
        field.LostKeyboardFocus += (_, _) => ShowAddress();
        field.PreviewMouseLeftButtonDown += (_, e) => { if (!field.IsKeyboardFocusWithin) { field.Focus(); e.Handled = true; } };
        field.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter && field.Text.Trim().Length > 0) { Go(Omnibox.Resolve(field.Text.Trim(), Shared.Prefs.Data.Engine, Shared.Prefs.Data.CustomEngine)); e.Handled = true; }
            else if (e.Key == Key.Escape) { ShowAddress(); if (View.Visibility == Visibility.Visible) View.Focus(); e.Handled = true; }
        };

        openIn.SetResourceReference(Control.ForegroundProperty, "Ink");
        WindowChrome.SetIsHitTestVisibleInChrome(openIn, true);
        System.Windows.Automation.AutomationProperties.SetAutomationId(openIn, "LittleOpenIn");
        openIn.ToolTip = "Ctrl+O";
        openIn.Click += (_, _) => OpenInAsked?.Invoke(this, null);
        Grid.SetColumn(openIn, 2); bar.Children.Add(openIn);
        caret.Click += (_, _) => ShowSpaces();
        Grid.SetColumn(caret, 3); bar.Children.Add(caret);
        shut.Margin = new Thickness(0, 0, 6, 0);
        shut.Click += (_, _) => Close();
        Grid.SetColumn(shut, 4); bar.Children.Add(shut);

        hint.SetResourceReference(TextBlock.ForegroundProperty, "Muted");
        body.Children.Add(hint);
        body.Children.Add(View);
        Grid.SetRow(body, 1);

        var grid = new Grid();
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition());
        grid.Children.Add(bar);
        grid.Children.Add(body);
        var frame = new Border { BorderThickness = new Thickness(1), Child = grid };
        frame.SetResourceReference(Border.BorderBrushProperty, "Hairline");
        Content = frame;

        SayTarget();
        SourceInitialized += (_, _) => Round();
        SizeChanged += (_, _) => { Round(); if (placed) { sizeSaved.Stop(); sizeSaved.Start(); } };
        Loaded += (_, _) => Dispatcher.BeginInvoke(() => placed = true, DispatcherPriority.ApplicationIdle);
        sizeSaved.Tick += (_, _) => { sizeSaved.Stop(); if (WindowState == WindowState.Normal) Shared.Prefs.Update(d => { d.LittleWidth = Math.Round(Width); d.LittleHeight = Math.Round(Height); }); };
        Activated += (_, _) => LastUsed = DateTime.UtcNow;
        Deactivated += (_, _) => LastUsed = DateTime.UtcNow;
        PreviewKeyDown += OnKey;
        Shared.Book.Changed += SayTarget;
        Closed += (_, _) => { Shared.Book.Changed -= SayTarget; sizeSaved.Stop(); };
    }

    static Button Glyph(string glyph, string name, string id, double size = 13)
    {
        var b = new Button { Content = glyph, FontSize = size, Width = 30, Height = 28, BorderThickness = new Thickness(0), Background = Brushes.Transparent, Cursor = Cursors.Hand, VerticalAlignment = VerticalAlignment.Center, ToolTip = name };
        b.SetResourceReference(Control.FontFamilyProperty, "Glyphs");
        b.SetResourceReference(Control.ForegroundProperty, "Ink");
        WindowChrome.SetIsHitTestVisibleInChrome(b, true);
        System.Windows.Automation.AutomationProperties.SetName(b, name);
        System.Windows.Automation.AutomationProperties.SetAutomationId(b, id);
        return b;
    }

    /// <summary>The button names the space a page goes to by default: the one you were last in.</summary>
    void SayTarget()
    {
        var target = Little.RecentSpace();
        var spaces = Shared.Prefs.Data.SpacesOn && Shared.Book.Spaces.Count > 1;
        openIn.Content = spaces ? $"Open in {target.Name}" : "Open in Search";
        System.Windows.Automation.AutomationProperties.SetName(openIn, openIn.Content.ToString());
        caret.Visibility = spaces ? Visibility.Visible : Visibility.Collapsed;
    }

    void ShowSpaces()
    {
        var menu = new ContextMenu { PlacementTarget = caret, Placement = PlacementMode.Bottom };
        var profiles = Shared.Book.Profiles.Count > 1;
        foreach (var s in Shared.Book.Spaces)
        {
            var target = s;
            var name = profiles ? $"{s.Name}  ·  {Shared.Book.Profiles.FirstOrDefault(p => p.Id == s.ProfileId)?.Name}" : s.Name;
            if (SpaceBook.StoreName(s) != SpaceBook.StoreName(Home)) name += "  (signs in again: reloads)";
            var item = new MenuItem { Header = name };
            item.Click += (_, _) => OpenInAsked?.Invoke(this, target);
            menu.Items.Add(item);
        }
        menu.IsOpen = true;
    }

    void OnKey(object sender, KeyEventArgs e)
    {
        var mods = Keyboard.Modifiers;
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (mods == ModifierKeys.Control && key == Key.W) { Close(); e.Handled = true; }
        else if (mods == ModifierKeys.Control && key == Key.L) { field.Focus(); e.Handled = true; }
        else if (mods == ModifierKeys.Control && key == Key.O) { OpenInAsked?.Invoke(this, null); e.Handled = true; }
        else if (mods == (ModifierKeys.Control | ModifierKeys.Alt) && key == Key.O) { ShowSpaces(); e.Handled = true; }
        else if (mods == ModifierKeys.Alt && key == Key.Left) { GoBack(); e.Handled = true; }
        else if (mods == ModifierKeys.Control && key == Key.R) { View.CoreWebView2?.Reload(); e.Handled = true; }
    }

    /// <summary>The page starts once the window is on screen (a web view needs its window).</summary>
    public async Task Start(CoreWebView2Environment environment)
    {
        var store = SpaceBook.StoreName(Home);
        if (store is null) await View.EnsureCoreWebView2Async(environment);
        else
        {
            var options = environment.CreateCoreWebView2ControllerOptions();
            options.ProfileName = store;
            await View.EnsureCoreWebView2Async(environment, options);
        }
        var core = View.CoreWebView2;
        core.Settings.IsStatusBarEnabled = true;
        MainWindow.ApplyColorScheme(core);
        await MainWindow.InstallScrollbars(core);
        var history = Shared.HistoryOf(Home.ProfileId);

        void Titled(object? _, object __) { Title = string.IsNullOrWhiteSpace(core.DocumentTitle) ? "Little window - Search" : core.DocumentTitle + " - Search"; history.Retitle(core.Source, core.DocumentTitle); }
        void Moved(object? _, object __) { if (core.Source is { Length: > 0 } s && s != "about:blank") { shownUrl = s; if (!field.IsKeyboardFocusWithin) ShowAddress(); } }
        void History(object? _, object __) => back.IsEnabled = core.CanGoBack;
        void Done(object? _, CoreWebView2NavigationCompletedEventArgs e) { LastUsed = DateTime.UtcNow; if (e.IsSuccess) { history.Record(core.Source, core.DocumentTitle); history.Save(); } }
        void Download(object? _, CoreWebView2DownloadStartingEventArgs e)
        {
            e.Handled = true;
            var path = Downloads.UniquePath(Shared.Prefs.EffectiveDownloadFolder, Path.GetFileName(e.ResultFilePath));
            e.ResultFilePath = path;
            Shared.Downloads.Begin(e.DownloadOperation, path);
        }
        async void Asked(object? _, CoreWebView2NewWindowRequestedEventArgs e)
        {
            if (NewWindowAsked is null) { e.Handled = true; core.Navigate(e.Uri); return; }
            var deferral = e.GetDeferral();
            try
            {
                var other = await NewWindowAsked(this);
                if (other?.View.CoreWebView2 is { } next) { e.NewWindow = next; other.Showing(e.Uri); }
                else { e.Handled = true; core.Navigate(e.Uri); }
            }
            catch (Exception ex) { App.Log(ex); }
            finally { deferral.Complete(); }
        }
        void Shut(object? _, object __) => Close();

        core.DocumentTitleChanged += Titled; unhook.Add(() => core.DocumentTitleChanged -= Titled);
        core.SourceChanged += Moved; unhook.Add(() => core.SourceChanged -= Moved);
        core.HistoryChanged += History; unhook.Add(() => core.HistoryChanged -= History);
        core.NavigationCompleted += Done; unhook.Add(() => core.NavigationCompleted -= Done);
        core.DownloadStarting += Download; unhook.Add(() => core.DownloadStarting -= Download);
        core.NewWindowRequested += Asked; unhook.Add(() => core.NewWindowRequested -= Asked);
        core.WindowCloseRequested += Shut; unhook.Add(() => core.WindowCloseRequested -= Shut);
        App.Trace("little: page started" + (store is null ? "" : " in store " + store));
    }

    public void Go(string url)
    {
        if (View.CoreWebView2 is not { } core) return;
        Showing(url);
        core.Navigate(url);
        View.Focus();
    }

    /// <summary>The window shows a page from here on (a navigation it made, or one handed to it).</summary>
    public void Showing(string url)
    {
        shownUrl = url;
        hint.Visibility = Visibility.Collapsed;
        View.Visibility = Visibility.Visible;
        ShowAddress();
    }

    /// <summary>Waits for an address: the field has the keys.</summary>
    public void AskAddress() => Dispatcher.BeginInvoke(() => { field.Focus(); Keyboard.Focus(field); }, DispatcherPriority.Input);

    void GoBack() { if (View.CoreWebView2 is { CanGoBack: true } c) c.GoBack(); }

    void ShowAddress()
    {
        if (field.IsKeyboardFocusWithin) return;
        field.Text = shownUrl.Length == 0 ? "" : Address_Short(shownUrl);
    }

    static string Address_Short(string url) => Search.Core.Address.Host(url) is { Length: > 0 } host ? host.StartsWith("www.") ? host[4..] : host : url;

    /// <summary>The page leaves this window for a window's row, running as it is; this window then closes.</summary>
    public WebView2 Release()
    {
        foreach (var u in unhook) try { u(); } catch { }
        unhook.Clear();
        var view = View;
        body.Children.Remove(view);
        View = new WebView2 { Visibility = Visibility.Hidden };
        return view;
    }

    void Round()
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        var scale = PresentationSource.FromVisual(this)?.CompositionTarget?.TransformToDevice.M11 ?? 1;
        Native.Round(hwnd, (int)(ActualWidth * scale), (int)(ActualHeight * scale), (int)(10 * scale));
    }
}
