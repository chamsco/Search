using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Threading;
using Search.Core;

namespace Search.App;

/// <summary>
/// What search-cli (AgentControl) may do with a window: list its tabs, open, show and close them, and the pill
/// over the bottom of the page while an agent drives it ("Claude Code is controlling Search · Stop").
/// The pill is a popup of Search's own, so a page can't draw over it or fake it.
/// </summary>
public partial class MainWindow
{
    internal IReadOnlyList<Tab> AgentTabs => Ordered().ToList();
    internal Tab? AgentLive => live;
    internal string AgentSpace => space.Name;
    internal Guid AgentWindowId => windowId;

    internal string AgentResolve(string typed) => Omnibox.Resolve(typed, engine, customEngine);

    /// <summary>A new tab with the page, or the empty tab you're on if that's where you are.</summary>
    internal Tab AgentOpen(string typed, bool forceNew)
    {
        var url = AgentResolve(typed);
        if (!forceNew && live is { IsBlank: true, IsPin: false } empty) { Navigate(url); return empty; }
        return Open(url);
    }

    internal Tab AgentNewTab() => NewTab();

    internal void AgentShow(Tab t)
    {
        if (t != live) Select(t);
        else if (t.View is null) ShowLive();
    }

    internal void AgentNavigate(Tab t, string typed)
    {
        AgentShow(t);
        Navigate(AgentResolve(typed));
    }

    internal void AgentClose(Tab t) => Close(t);

    /// <summary>Search's own pages (Settings, Passwords, History…) and the engine's: never driven or read from the command line.</summary>
    internal static bool AgentOffLimits(string url)
    {
        if (InternalPages.Parse(url) is not null || PageUrl(url) is not null) return true;
        if (!Uri.TryCreate(url, UriKind.Absolute, out var u)) return false;
        return u.Host.Equals(PagesHost, StringComparison.OrdinalIgnoreCase) || u.Scheme is "edge" or "chrome" or "devtools" or "chrome-extension" or "extension";
    }

    // MARK: - the pill

    Popup? agentPill;
    TextBlock? agentPillText;
    DispatcherTimer? agentPillHide;

    /// <summary>Shown while commands come, and for 3 seconds after the last one, so a burst of them shows one steady pill.</summary>
    internal void ShowAgentPill(string line)
    {
        if (agentPill is null) BuildAgentPill();
        agentPillText!.Text = line;
        AutomationPropertiesName(agentPill!.Child, line);
        PlaceAgentPill();
        if (!agentPill!.IsOpen) { agentPill.IsOpen = true; App.Trace("agent pill shown: " + line); }
        agentPillHide!.Stop();
        agentPillHide.Start();
    }

    internal void HideAgentPill()
    {
        if (agentPill is { IsOpen: true }) { agentPill.IsOpen = false; App.Trace("agent pill hidden"); }
    }

    static void AutomationPropertiesName(UIElement e, string name) => System.Windows.Automation.AutomationProperties.SetName(e, name);

    void BuildAgentPill()
    {
        agentPillText = new TextBlock { FontSize = 12.5, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(2, 0, 10, 0) };
        agentPillText.SetResourceReference(TextBlock.ForegroundProperty, "Ink");
        var dot = new System.Windows.Shapes.Ellipse { Width = 8, Height = 8, Fill = new SolidColorBrush(Color.FromRgb(0xD9, 0x77, 0x57)), Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center };
        var stop = new Button { Content = "Stop", Padding = new Thickness(10, 2, 10, 2), FontSize = 12, Cursor = System.Windows.Input.Cursors.Hand, VerticalAlignment = VerticalAlignment.Center };
        System.Windows.Automation.AutomationProperties.SetAutomationId(stop, "AgentStop");
        stop.ToolTip = "Turn off Settings › General › Let agents control Search";
        stop.Click += (_, _) =>
        {
            Shared.Prefs.Update(d => d.AgentControl = false);
            App.Trace("agent control stopped from the pill");
            HideAgentPill();
        };
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        row.Children.Add(dot); row.Children.Add(agentPillText); row.Children.Add(stop);
        var sheet = new Border { Padding = new Thickness(14, 6, 6, 6), CornerRadius = new CornerRadius(18), Margin = new Thickness(18, 8, 18, 22), Child = row };
        sheet.SetResourceReference(StyleProperty, "Sheet");
        sheet.CornerRadius = new CornerRadius(18);
        sheet.Effect = new DropShadowEffect { Color = Colors.Black, Opacity = 0.14, BlurRadius = 18, ShadowDepth = 5, Direction = 270 };
        System.Windows.Automation.AutomationProperties.SetAutomationId(sheet, "AgentPill");
        agentPill = new Popup { AllowsTransparency = true, Placement = PlacementMode.Relative, PlacementTarget = Card, StaysOpen = true, Child = sheet, PopupAnimation = PopupAnimation.Fade };
        agentPillHide = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
        agentPillHide.Tick += (_, _) => { agentPillHide.Stop(); HideAgentPill(); };
        Card.SizeChanged += (_, _) => { if (agentPill.IsOpen) PlaceAgentPill(); };
        LocationChanged += (_, _) => { if (agentPill.IsOpen) { agentPill.HorizontalOffset += 0.01; PlaceAgentPill(); } };
        StateChanged += (_, _) => { if (WindowState == WindowState.Minimized) HideAgentPill(); };
        Closed += (_, _) => HideAgentPill();
    }

    void PlaceAgentPill()
    {
        if (agentPill?.Child is not FrameworkElement child) return;
        child.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        agentPill.HorizontalOffset = Math.Max(0, (Card.ActualWidth - child.DesiredSize.Width) / 2);
        agentPill.VerticalOffset = Math.Max(0, Card.ActualHeight - child.DesiredSize.Height);
    }
}
