using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Search.Core;

namespace Search.App;

/// <summary>
/// Locked spaces (Zen, 4 Dec 2026): a space can be locked from its right-click menu. Its tabs and pages stay hidden
/// until Windows Hello (face, fingerprint or the PC's PIN) says it's you. Once unlocked it stays open until
/// Search quits or "Lock Spaces Now" is chosen.
/// </summary>
public partial class MainWindow
{
    /// <summary>Spaces unlocked since Search started, shared by every window.</summary>
    static readonly HashSet<Guid> Unlocked = [];
    Border? lockCover;
    bool unlocking;

    bool LockedNow(Space s) => s.Locked && !Unlocked.Contains(s.Id);

    /// <summary>The column's rows and the page hide behind a card while the space is locked; asks once on the way in.</summary>
    void ApplyLock(bool ask = true)
    {
        var locked = LockedNow(space);
        var cover = LockCover();
        cover.Visibility = locked ? Visibility.Visible : Visibility.Collapsed;
        var shown = locked ? Visibility.Hidden : Visibility.Visible;
        TabArea.Visibility = shown;
        PinGrid.Visibility = shown;
        TopScroll.Visibility = shown;
        Stage.Visibility = shown;
        App.Trace($"space {space.Name} {(locked ? "locked" : "open")}");
        if (locked && ask && IsActive) _ = Unlock();
    }

    Border LockCover()
    {
        if (lockCover is not null) return lockCover;
        var glyph = new TextBlock { Text = "\uE72E", FontFamily = (FontFamily)FindResource("Glyphs"), FontSize = 28, HorizontalAlignment = HorizontalAlignment.Center };
        glyph.SetResourceReference(TextBlock.ForegroundProperty, "Muted");
        var title = new TextBlock { Text = "This space is locked", FontSize = 18, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 14, 0, 4), HorizontalAlignment = HorizontalAlignment.Center };
        title.SetResourceReference(TextBlock.ForegroundProperty, "Ink");
        var line = new TextBlock { Text = "Its tabs stay hidden until you confirm it's you.", FontSize = 13, HorizontalAlignment = HorizontalAlignment.Center };
        line.SetResourceReference(TextBlock.ForegroundProperty, "Muted");
        var button = new Button { Content = "Unlock", MinWidth = 110, Height = 30, Margin = new Thickness(0, 18, 0, 0), HorizontalAlignment = HorizontalAlignment.Center };
        System.Windows.Automation.AutomationProperties.SetAutomationId(button, "UnlockSpace");
        button.Click += (_, _) => _ = Unlock();
        lockCover = new Border
        {
            Visibility = Visibility.Collapsed,
            Child = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { glyph, title, line, button } },
        };
        lockCover.SetResourceReference(Border.BackgroundProperty, "Ground");
        System.Windows.Automation.AutomationProperties.SetAutomationId(lockCover, "LockCover");
        ((Grid)Card.Child).Children.Add(lockCover);
        return lockCover;
    }

    async Task Unlock()
    {
        if (unlocking || !LockedNow(space)) return;
        unlocking = true;
        try
        {
            var want = space;
            var ok = await Hello.Prove($"Unlock the {want.Name} space");
            App.Trace($"unlock {want.Name}: {(ok ? "yes" : "no")}");
            if (!ok) return;
            Unlocked.Add(want.Id);
            foreach (var w in Application.Current.Windows.OfType<MainWindow>()) w.ApplyLock(ask: false);
            if (want == space) ShowLive();
        }
        finally { unlocking = false; }
    }

    /// <summary>Space menu › Lock Space: on at once (you are in it, so it stays open for now); off only once it's you.</summary>
    async Task ToggleLock(Space s)
    {
        if (s.Locked && !await Hello.Prove($"Stop locking the {s.Name} space")) return;
        var on = !s.Locked;
        if (on) Unlocked.Add(s.Id);
        Shared.Book.UpdateSpace(s.Id, x => x.Locked = on);
        App.Trace($"space {s.Name} lock {(on ? "on" : "off")}");
        foreach (var w in Application.Current.Windows.OfType<MainWindow>()) w.ApplyLock(ask: false);
    }

    /// <summary>Every locked space closes again, in every window.</summary>
    void LockNow()
    {
        Unlocked.Clear();
        App.Trace("spaces locked now");
        foreach (var w in Application.Current.Windows.OfType<MainWindow>()) w.ApplyLock(ask: false);
    }
}
