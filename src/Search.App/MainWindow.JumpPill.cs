using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace Search.App;

/// <summary>
/// The way back to the tab you are on (Zen's "scroll to tab"): once the column's list has been scrolled so
/// that the live tab is out of sight, a pill with its icon and an arrow springs out of the edge it went past.
/// Resting on it for a moment opens "Scroll to tab" beside the icon; pressing it brings the tab back into view.
/// Choosing a tab that is out of sight (Ctrl+Tab, a new tab at the end) scrolls the list to it first, as Zen does,
/// so the pill only stands for a tab you scrolled away from.
/// </summary>
public partial class MainWindow
{
    bool jumpShown, jumpExpanded, jumpSeen;
    string jumpDirection = "";
    Tab? jumpWatched;
    DispatcherTimer? jumpHover;
    EventHandler? jumpTween;

    void InitJumpPill()
    {
        TabScroll.ScrollChanged += (_, _) => CheckJumpPill();
        TabArea.SizeChanged += (_, _) => CheckJumpPill();
        jumpHover = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
        jumpHover.Tick += (_, _) => { jumpHover.Stop(); if (jumpShown) ExpandJumpPill(true); };
    }

    /// <summary>The live tab's row in the column's list, when it has one there (a pin or a tab in a folded group has none).</summary>
    FrameworkElement? LiveRow()
    {
        if (live is null || live.IsPin || !TabScroll.IsVisible) return null;
        return TabList.ItemContainerGenerator.ContainerFromItem(live) as FrameworkElement;
    }

    /// <summary>Where the row sits against the list's window: its top and bottom, 0 being the top of what shows.</summary>
    (double top, double bottom)? RowSpan(FrameworkElement row)
    {
        if (!row.IsVisible || row.ActualHeight <= 0) return null;
        try
        {
            var r = row.TransformToAncestor(TabScroll).TransformBounds(new Rect(row.RenderSize));
            return (r.Top, r.Bottom);
        }
        catch (InvalidOperationException) { return null; }
    }

    /// <summary>After a tab is chosen: a tab out of sight is scrolled to, and the pill follows the new tab.</summary>
    void JumpFollowLive(int tries = 3)
    {
        Dispatcher.BeginInvoke(() =>
        {
            if (jumpWatched != live) { jumpWatched = live; jumpSeen = false; }
            // A row just added may not be laid out yet: look again once the window is idle.
            if (LiveRow() is not { } row || RowSpan(row) is not { } span)
            {
                if (tries > 0 && live is { IsPin: false }) JumpFollowLive(tries - 1);
                return;
            }
            if (span.bottom <= 0 || span.top >= TabScroll.ViewportHeight) { App.Trace("list follows the live tab"); ScrollRowIntoView(row, animate: false); }
            CheckJumpPill();
        }, tries == 3 ? DispatcherPriority.Loaded : DispatcherPriority.ContextIdle);
    }

    void CheckJumpPill()
    {
        if (jumpWatched != live) { jumpWatched = live; jumpSeen = false; }
        var row = LiveRow();
        var span = row is null ? null : RowSpan(row);
        if (span is null || TabScroll.ScrollableHeight <= 0 || libraryOpen) { HideJumpPill(); return; }
        var (top, bottom) = span.Value;
        var inView = bottom > 0 && top < TabScroll.ViewportHeight;
        if (inView) jumpSeen = true;
        // Like Zen: only a tab that was in sight and then scrolled away gets the pill.
        if (inView || !jumpSeen) { HideJumpPill(); return; }
        ShowJumpPill(bottom <= 0 ? "up" : "down");
    }

    void ShowJumpPill(string direction)
    {
        JumpMark.Content = live;
        if (jumpShown && direction == jumpDirection) return;
        var wasShown = jumpShown;
        jumpShown = true;
        jumpDirection = direction;
        var up = direction == "up";
        JumpPill.VerticalAlignment = up ? VerticalAlignment.Top : VerticalAlignment.Bottom;
        JumpPill.RenderTransformOrigin = new Point(0.5, up ? 0 : 1);
        JumpArrow.Text = up ? "\uE70E" : "\uE70D";
        JumpPill.Visibility = Visibility.Visible;
        App.Trace($"jump pill shown {direction} for {live?.Label}");
        if (wasShown || !Moves) { ResetJumpMotion(); return; }
        // Springs out of the edge it is anchored to: from half size, 10 px nearer the edge, and transparent.
        var spring = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.55 };
        var time = TimeSpan.FromMilliseconds(320);
        JumpScale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(0.5, 1, time) { EasingFunction = spring });
        JumpScale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(0.5, 1, time) { EasingFunction = spring });
        JumpSlide.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(up ? -10 : 10, 0, time) { EasingFunction = spring });
        JumpPill.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(160)));
    }

    void ResetJumpMotion()
    {
        JumpScale.BeginAnimation(ScaleTransform.ScaleXProperty, null); JumpScale.ScaleX = 1;
        JumpScale.BeginAnimation(ScaleTransform.ScaleYProperty, null); JumpScale.ScaleY = 1;
        JumpSlide.BeginAnimation(TranslateTransform.YProperty, null); JumpSlide.Y = 0;
        JumpPill.BeginAnimation(OpacityProperty, null); JumpPill.Opacity = 1;
    }

    void HideJumpPill()
    {
        if (!jumpShown) return;
        jumpShown = false;
        jumpDirection = "";
        jumpHover?.Stop();
        App.Trace("jump pill hidden");
        if (!Moves) { JumpPill.Visibility = Visibility.Collapsed; ExpandJumpPill(false, instant: true); return; }
        var fade = new DoubleAnimation(JumpPill.Opacity, 0, TimeSpan.FromMilliseconds(120));
        fade.Completed += (_, _) => { if (!jumpShown) { JumpPill.Visibility = Visibility.Collapsed; ExpandJumpPill(false, instant: true); } };
        JumpPill.BeginAnimation(OpacityProperty, fade);
        var shrink = new DoubleAnimation(1, 0.8, TimeSpan.FromMilliseconds(120));
        JumpScale.BeginAnimation(ScaleTransform.ScaleXProperty, shrink);
        JumpScale.BeginAnimation(ScaleTransform.ScaleYProperty, shrink);
    }

    /// <summary>The label opens from behind the icon once the pointer has settled, overshooting a little, and leaves first on the way back.</summary>
    void ExpandJumpPill(bool open, bool instant = false)
    {
        if (jumpExpanded == open && !instant) return;
        jumpExpanded = open;
        var face = new Typeface(JumpLabel.FontFamily, JumpLabel.FontStyle, JumpLabel.FontWeight, JumpLabel.FontStretch);
        var full = Math.Ceiling(new FormattedText(JumpLabel.Text, System.Globalization.CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, face,
            JumpLabel.FontSize, Brushes.Black, VisualTreeHelper.GetDpi(JumpLabel).PixelsPerDip).WidthIncludingTrailingWhitespace) + 1;
        var toWidth = open ? full : 0;
        var toMargin = new Thickness(open ? 6 : 0, 0, 0, 0);
        if (open) App.Trace("jump pill opened"); // traced on both paths: with animations off (as on the CI runner) the label opens at once
        if (instant || !Moves)
        {
            JumpLabel.BeginAnimation(WidthProperty, null); JumpLabel.BeginAnimation(OpacityProperty, null); JumpLabel.BeginAnimation(MarginProperty, null);
            JumpLabel.Width = toWidth; JumpLabel.Opacity = open ? 1 : 0; JumpLabel.Margin = toMargin;
            return;
        }
        var time = TimeSpan.FromMilliseconds(open ? 280 : 200);
        IEasingFunction ease = open ? new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.35 } : new CubicEase { EasingMode = EasingMode.EaseOut };
        JumpLabel.BeginAnimation(WidthProperty, new DoubleAnimation(toWidth, time) { EasingFunction = ease });
        JumpLabel.BeginAnimation(MarginProperty, new ThicknessAnimation(toMargin, time) { EasingFunction = ease });
        // The text waits for the pill to make room for it, and leaves before the pill closes over it.
        JumpLabel.BeginAnimation(OpacityProperty, open
            ? new DoubleAnimation(1, TimeSpan.FromMilliseconds(160)) { BeginTime = TimeSpan.FromMilliseconds(100) }
            : new DoubleAnimation(0, TimeSpan.FromMilliseconds(90)));
    }

    void JumpPill_Enter(object sender, MouseEventArgs e) { if (!jumpExpanded) { jumpHover?.Stop(); jumpHover?.Start(); } }

    void JumpPill_Leave(object sender, MouseEventArgs e) { jumpHover?.Stop(); ExpandJumpPill(false); }

    void JumpPill_Click(object sender, RoutedEventArgs e)
    {
        if (LiveRow() is not { } row) { HideJumpPill(); return; }
        App.Trace($"jumped to tab {live?.Label}");
        ScrollRowIntoView(row, animate: Moves);
    }

    /// <summary>Scrolls the list just far enough for the row to show whole, with a little room beyond it.</summary>
    void ScrollRowIntoView(FrameworkElement row, bool animate)
    {
        if (RowSpan(row) is not { } span) return;
        const double room = 12;
        var from = TabScroll.VerticalOffset;
        var to = from;
        if (span.top < room) to = from + span.top - room;
        else if (span.bottom > TabScroll.ViewportHeight - room) to = from + span.bottom - TabScroll.ViewportHeight + room;
        to = Math.Clamp(to, 0, TabScroll.ScrollableHeight);
        if (Math.Abs(to - from) < 0.5) return;
        if (jumpTween is not null) { CompositionTarget.Rendering -= jumpTween; jumpTween = null; }
        if (!animate) { TabScroll.ScrollToVerticalOffset(to); return; }
        var started = DateTime.UtcNow;
        var length = Math.Clamp(Math.Abs(to - from) / 4, 220, 420);
        jumpTween = (_, _) =>
        {
            var t = Math.Min(1, (DateTime.UtcNow - started).TotalMilliseconds / length);
            var eased = 1 - Math.Pow(1 - t, 3);
            TabScroll.ScrollToVerticalOffset(from + (to - from) * eased);
            if (t >= 1 && jumpTween is not null) { CompositionTarget.Rendering -= jumpTween; jumpTween = null; }
        };
        CompositionTarget.Rendering += jumpTween;
    }
}
