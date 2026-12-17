using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Microsoft.Web.WebView2.Core;
using Search.Core;

namespace Search.App;

/// <summary>The Gemini key, for sorting the Trove with Gemini. Kept protected for this Windows account (DPAPI), never sent to a page.</summary>
public static class GeminiKey
{
    static string FilePath => Store.File("gemini-key.bin");
    public static bool Has => File.Exists(FilePath);
    public static void Write(string key)
    {
        if (key.Trim().Length == 0) { Forget(); return; }
        try { File.WriteAllBytes(FilePath, ProtectedData.Protect(Encoding.UTF8.GetBytes(key.Trim()), null, DataProtectionScope.CurrentUser)); }
        catch (Exception e) { App.Log(e); }
    }
    public static string Read()
    {
        try { return Has ? Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(FilePath), null, DataProtectionScope.CurrentUser)) : ""; }
        catch { return ""; }
    }
    public static void Forget() { try { File.Delete(FilePath); } catch { } }
}

/// <summary>
/// Sorting with Gemini, when the person turns it on: the kind, title, address and a few lines of text go to Google's
/// Gemini API with the list of topics, and one topic comes back (an enum answer, so it can't invent a shelf). Files and
/// pictures themselves never leave the PC. Any failure leaves the topic the rules chose.
/// </summary>
public static class GeminiSorter
{
    static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(15) };
    public static string? LastError { get; private set; }

    public static async Task<string?> Classify(TroveItem i, IReadOnlyList<string> topics, string model, string key)
    {
        var what = $"Kind: {i.Kind}\nTitle: {i.Title}\nAddress: {i.Url}\nFile name: {System.IO.Path.GetFileName(i.Path)}\nText: {(i.Text.Length > 600 ? i.Text[..600] : i.Text)}";
        var body = new
        {
            contents = new[] { new { parts = new[] { new { text = "Choose the one topic this saved item belongs under in a personal collection of saved links, files, images and notes.\n\n" + what } } } },
            generationConfig = new { responseMimeType = "text/x.enum", responseSchema = new { type = "STRING", @enum = topics } },
        };
        var model_ = Uri.EscapeDataString(string.IsNullOrWhiteSpace(model) ? "gemini-flash-latest" : model.Trim());
        using var req = new HttpRequestMessage(HttpMethod.Post, $"https://generativelanguage.googleapis.com/v1beta/models/{model_}:generateContent")
        {
            Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json"),
        };
        req.Headers.Add("x-goog-api-key", key);
        try
        {
            using var res = await Http.SendAsync(req);
            var json = await res.Content.ReadAsStringAsync();
            if (!res.IsSuccessStatusCode) { LastError = $"Gemini said {(int)res.StatusCode}"; App.Trace("trove gemini failed " + (int)res.StatusCode); return null; }
            using var doc = JsonDocument.Parse(json);
            var text = doc.RootElement.GetProperty("candidates")[0].GetProperty("content").GetProperty("parts")[0].GetProperty("text").GetString()?.Trim().Trim('"');
            LastError = null;
            return topics.FirstOrDefault(t => string.Equals(t, text, StringComparison.OrdinalIgnoreCase));
        }
        catch (Exception e) { LastError = "Gemini could not be reached"; App.Trace("trove gemini error " + e.GetType().Name); return null; }
    }
}

/// <summary>
/// The Trove: what was the Library, with a shelf of its own for what you keep. Right-click a link, an image, some text or a page
/// to keep it; finished downloads and screenshots go in by themselves. Hovering the door lights it up, its tiles shuffle like
/// Zen's sprite and the four newest things rise over the bottom of the tabs (Zen's library stack, Rainbow's Trove wash).
/// </summary>
public partial class MainWindow
{
    Trove TroveData => Shared.TroveOf(profileId);
    static readonly HttpClient TroveHttp = new() { Timeout = TimeSpan.FromSeconds(20) };
    static string MediaDir { get { var d = Store.File("trove-media"); Directory.CreateDirectory(d); return d; } }
    static string ThumbOf(Guid id) => System.IO.Path.Combine(MediaDir, id.ToString("N") + ".jpg");

    // ---------- keeping things ----------

    TroveItem Keep(TroveItem item)
    {
        var kept = TroveData.Add(item);
        App.Trace($"trove saved {kept.Kind.ToString().ToLowerInvariant()} \"{kept.Title}\" under {kept.Topic}");
        TroveNudge();
        _ = SortWithGemini(kept.Id);
        return kept;
    }

    async Task SortWithGemini(Guid id)
    {
        var d = Shared.Prefs.Data;
        if (d.TroveSorter != "gemini" || !GeminiKey.Has || TroveData.Find(id) is not { UserTopic: false } i) return;
        var topic = await GeminiSorter.Classify(i, TroveSorter.Choices(TroveData.Topics()), d.TroveModel, GeminiKey.Read());
        if (topic is null) { PostToPages(TroveMessage(), "trove"); return; }
        TroveData.Sort(id, topic, "gemini");
        App.Trace($"trove gemini sorted under {topic}");
    }

    async Task<TroveItem?> KeepPage(Tab? t)
    {
        if (t is null || t.IsBlank || t.IsInternal) return null;
        var text = "";
        try
        {
            if (t.View?.CoreWebView2 is { } core)
            {
                var raw = await core.ExecuteScriptAsync("(document.querySelector('meta[property=\"og:description\"]')||document.querySelector('meta[name=\"description\"]'))?.content||''");
                text = JsonSerializer.Deserialize<string>(raw) ?? "";
            }
        }
        catch { }
        var item = Keep(new TroveItem { Kind = TroveKind.Link, Url = t.Url, Title = t.Label, Text = text.Length > 400 ? text[..400] : text });
        // A picture of the page as it looks now, for its card.
        try
        {
            if (t.View?.CoreWebView2 is { } c && !File.Exists(ThumbOf(item.Id)))
            {
                using var ms = new MemoryStream();
                await c.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png, ms);
                WriteThumb(ms.ToArray(), item.Id);
                TroveNudge(false);
            }
        }
        catch (Exception ex) { App.Log(ex); }
        return item;
    }

    async Task KeepImage(string src, string page, string title)
    {
        var item = Keep(new TroveItem { Kind = TroveKind.Image, Url = src, Title = string.IsNullOrWhiteSpace(title) ? Address.Pretty(page) : title, Text = page });
        try
        {
            if (!src.StartsWith("http", StringComparison.OrdinalIgnoreCase)) return;
            var bytes = await TroveHttp.GetByteArrayAsync(src);
            var ext = System.IO.Path.GetExtension(new Uri(src).AbsolutePath) is { Length: > 1 and < 6 } e ? e : ".img";
            var file = System.IO.Path.Combine(MediaDir, item.Id.ToString("N") + "-full" + ext);
            await File.WriteAllBytesAsync(file, bytes);
            if (TroveData.Find(item.Id) is { } i) i.Path = file;
            WriteThumb(bytes, item.Id);
            TroveNudge(false);
        }
        catch (Exception ex) { App.Trace("trove image kept as an address only: " + ex.GetType().Name); }
    }

    void KeepNote(string text, string page) =>
        Keep(new TroveItem { Kind = TroveKind.Note, Text = text.Length > 2000 ? text[..2000] : text, Title = text.Length > 60 ? text[..60].Trim() + "…" : text.Trim(), Url = page });

    void KeepFile(string path, string from)
    {
        if (!Shared.Prefs.Data.TroveCatch) return;
        Keep(new TroveItem { Kind = TroveKind.File, Path = path, Title = System.IO.Path.GetFileName(path), Url = from });
    }

    void KeepScreenshot(string path, byte[] png, Tab? t)
    {
        if (!Shared.Prefs.Data.TroveCatch) return;
        var item = Keep(new TroveItem { Kind = TroveKind.Screenshot, Path = path, Title = t?.Label ?? System.IO.Path.GetFileNameWithoutExtension(path), Url = t?.Url ?? "" });
        WriteThumb(png, item.Id);
        TroveNudge(false);
    }

    /// <summary>A small JPEG of a picture, for cards and the hover stack.</summary>
    static void WriteThumb(byte[] bytes, Guid id)
    {
        try
        {
            using var src = new MemoryStream(bytes);
            var img = new BitmapImage();
            img.BeginInit(); img.CacheOption = BitmapCacheOption.OnLoad; img.DecodePixelWidth = 360; img.StreamSource = src; img.EndInit();
            // Pages are drawn on a see-through ground here, and a JPEG has no see-through: lay the picture on white first, or it comes out black.
            var flat = new DrawingVisual();
            using (var dc = flat.RenderOpen())
            {
                dc.DrawRectangle(Brushes.White, null, new Rect(0, 0, img.PixelWidth, img.PixelHeight));
                dc.DrawImage(img, new Rect(0, 0, img.PixelWidth, img.PixelHeight));
            }
            var rt = new RenderTargetBitmap(img.PixelWidth, img.PixelHeight, 96, 96, PixelFormats.Pbgra32);
            rt.Render(flat);
            var enc = new JpegBitmapEncoder { QualityLevel = 78 };
            enc.Frames.Add(BitmapFrame.Create(rt));
            using var f = File.Create(ThumbOf(id));
            enc.Save(f);
        }
        catch (Exception e) { App.Trace("trove thumb skipped: " + e.GetType().Name); }
    }

    /// <summary>Right-click on a page: keep the link, the image, the words picked out, or the page itself.</summary>
    void AddTroveMenu(Tab t, CoreWebView2 core, CoreWebView2ContextMenuRequestedEventArgs e)
    {
        if (environment is null) return;
        var target = e.ContextMenuTarget;
        var page = target.PageUri;
        if (InternalPages.Parse(t.Url) is not null || page.StartsWith("https://" + PagesHost, StringComparison.OrdinalIgnoreCase)) return;
        (string Label, Action Act)? pick = null;
        if (target.HasLinkUri && target.LinkUri.StartsWith("http", StringComparison.OrdinalIgnoreCase))
        {
            var url = target.LinkUri; var text = target.HasLinkText ? target.LinkText : "";
            pick = ("Save Link to Trove", () => Keep(new TroveItem { Kind = TroveKind.Link, Url = url, Title = string.IsNullOrWhiteSpace(text) ? Address.Pretty(url) : text.Trim(), Text = "" }));
        }
        else if (target.Kind == CoreWebView2ContextMenuTargetKind.Image && target.HasSourceUri)
        {
            var src = target.SourceUri;
            pick = ("Save Image to Trove", () => _ = KeepImage(src, page, t.Label));
        }
        else if (target.HasSelection && !string.IsNullOrWhiteSpace(target.SelectionText))
        {
            var words = target.SelectionText;
            pick = ("Save Selection to Trove", () => KeepNote(words, page));
        }
        else if (target.Kind == CoreWebView2ContextMenuTargetKind.Page)
            pick = ("Save Page to Trove", () => _ = KeepPage(t));
        if (pick is not { } p) return;
        var item = environment.CreateContextMenuItem(p.Label, null, CoreWebView2ContextMenuItemKind.Command);
        item.CustomItemSelected += (_, _) => Dispatcher.BeginInvoke(p.Act);
        e.MenuItems.Insert(0, environment.CreateContextMenuItem("", null, CoreWebView2ContextMenuItemKind.Separator));
        e.MenuItems.Insert(0, item);
        App.Trace("trove menu " + p.Label);
    }

    // ---------- the Trove's page ----------

    object TroveMessage() => new
    {
        type = "trove",
        sorter = Shared.Prefs.Data.TroveSorter,
        model = Shared.Prefs.Data.TroveModel,
        hasKey = GeminiKey.Has,
        keyError = GeminiSorter.LastError,
        catchFiles = Shared.Prefs.Data.TroveCatch,
        topics = TroveSorter.Choices(TroveData.Topics()),
        items = TroveData.Items.Select(i => new
        {
            id = i.Id, kind = i.Kind.ToString().ToLowerInvariant(), title = i.Title, url = i.Url, text = i.Text, path = i.Path,
            topic = i.Topic, by = i.SortedBy, added = i.Added.ToUniversalTime().ToString("o"), thumb = File.Exists(ThumbOf(i.Id)),
        }),
    };

    bool TroveMessageHandled(string type, JsonElement m, CoreWebView2 core)
    {
        string S(string k) => m.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";
        Guid? G(string k) => Guid.TryParse(S(k), out var g) ? g : null;
        var item = G("id") is Guid id ? TroveData.Find(id) : null;
        switch (type)
        {
            case "trove.get": Send(core, TroveMessage()); return true;
            case "trove.thumb":
                if (item is not null && File.Exists(ThumbOf(item.Id)))
                    Send(core, new { type = "trove.thumb", id = item.Id, src = "data:image/jpeg;base64," + Convert.ToBase64String(File.ReadAllBytes(ThumbOf(item.Id))) });
                return true;
            case "trove.open": if (item is not null) OpenTroveItem(item); return true;
            case "trove.show":
                if (item is not null && File.Exists(item.Path)) System.Diagnostics.Process.Start("explorer.exe", $"/select,\"{item.Path}\"");
                return true;
            case "trove.remove":
                if (item is not null) { TroveData.Remove(item.Id); try { File.Delete(ThumbOf(item.Id)); if (item.Path.StartsWith(MediaDir, StringComparison.OrdinalIgnoreCase)) File.Delete(item.Path); } catch { } }
                return true;
            case "trove.topic": if (item is not null) TroveData.Sort(item.Id, S("topic"), "you"); return true;
            case "trove.rename": if (item is not null) TroveData.Rename(item.Id, S("title")); return true;
            case "trove.note": if (S("text").Trim() is { Length: > 0 } note) KeepNote(note, ""); return true;
            case "trove.sorter":
                var sorter = S("sorter") == "gemini" ? "gemini" : "rules";
                var model = S("model").Trim();
                Shared.Prefs.Update(d => { d.TroveSorter = sorter; if (model.Length > 0) d.TroveModel = model; });
                if (m.TryGetProperty("catch", out var c) && c.ValueKind is JsonValueKind.True or JsonValueKind.False) Shared.Prefs.Update(d => d.TroveCatch = c.GetBoolean());
                Send(core, TroveMessage());
                return true;
            case "trove.key": GeminiKey.Write(S("key")); Send(core, TroveMessage()); return true;
            case "trove.forgetKey": GeminiKey.Forget(); Shared.Prefs.Update(d => d.TroveSorter = "rules"); Send(core, TroveMessage()); return true;
            case "trove.resort":
                // Everything not sorted by hand, sorted again (with Gemini when it is on, by the rules otherwise).
                foreach (var i in TroveData.Items.Where(i => !i.UserTopic).ToList())
                {
                    if (Shared.Prefs.Data.TroveSorter == "gemini" && GeminiKey.Has) _ = SortWithGemini(i.Id);
                    else TroveData.Sort(i.Id, TroveSorter.Rules(i), "rules");
                }
                return true;
        }
        return false;
    }

    void OpenTroveItem(TroveItem i)
    {
        if (libraryOpen && i.Kind is TroveKind.Link) CloseLibrary();
        try
        {
            switch (i.Kind)
            {
                case TroveKind.Link: Open(i.Url); break;
                case TroveKind.File or TroveKind.Screenshot when File.Exists(i.Path):
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(i.Path) { UseShellExecute = true }); break;
                case TroveKind.Image when i.Url.StartsWith("http", StringComparison.OrdinalIgnoreCase): Open(i.Url); break;
                default: OpenLibrary("trove"); break;
            }
        }
        catch (Exception e) { App.Log(e); }
    }

    void OnTroveChanged()
    {
        PostToPages(TroveMessage(), "trove");
        if (troveStackOpen) FillTroveStack();
    }

    // ---------- the door: it lights up, its tiles shuffle, the four newest rise ----------

    readonly List<(Rectangle Tile, Rect From, Rect To)> troveTiles = [];
    Ellipse? troveGlow;
    bool troveStackOpen;
    System.Windows.Threading.DispatcherTimer? troveClose;
    double troveMaskP;

    /// <summary>Rainbow's Trove mark, four tiles of a board: on hover they swap heights (a short sprite, played forward and back) and fill with light.</summary>
    FrameworkElement TroveIcon(bool withTiles)
    {
        var canvas = new Canvas { Width = 16, Height = 16 };
        (Rect A, Rect B)[] tiles =
        [
            (new Rect(2, 2, 5, 6), new Rect(2, 2, 5, 4)),
            (new Rect(9, 2, 5, 4), new Rect(9, 2, 5, 6)),
            (new Rect(2, 10, 5, 4), new Rect(2, 8, 5, 6)),
            (new Rect(9, 8, 5, 6), new Rect(9, 10, 5, 4)),
        ];
        foreach (var (a, b) in tiles)
        {
            var r = new Rectangle { Width = a.Width, Height = a.Height, RadiusX = 1.2, RadiusY = 1.2, StrokeThickness = 1.25, Fill = new SolidColorBrush(Colors.Transparent) };
            r.SetBinding(Shape.StrokeProperty, new System.Windows.Data.Binding("Foreground") { RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.FindAncestor, typeof(Button), 1) });
            Canvas.SetLeft(r, a.X); Canvas.SetTop(r, a.Y);
            canvas.Children.Add(r);
            if (withTiles) troveTiles.Add((r, a, b));
        }
        return new Viewbox { Width = 16, Height = 16, Child = canvas };
    }

    void BuildTroveDoor()
    {
        LibraryDoor.Content = TroveIcon(true);
        TopLibraryDoor.Content = TroveIcon(false);
        troveGlow = TroveGlow;
        LibraryDoor.MouseEnter += (_, _) => { troveClose?.Stop(); PlayTroveIcon(true); OpenTroveStack(); };
        LibraryDoor.MouseLeave += (_, _) => { PlayTroveIcon(false); ScheduleTroveClose(); };
        TroveStack.MouseEnter += (_, _) => troveClose?.Stop();
        TroveStack.MouseLeave += (_, _) => ScheduleTroveClose();
        LibraryDoor.PreviewMouseLeftButtonDown += (_, _) => CloseTroveStack();
        TroveData.Changed += OnTroveChanged;
        Closed += (_, _) => TroveData.Changed -= OnTroveChanged;
    }

    void PlayTroveIcon(bool on)
    {
        App.Trace("trove icon " + (on ? "lit" : "dim"));
        var ms = on ? 350 : 300;
        var i = 0;
        foreach (var (tile, from, to) in troveTiles)
        {
            var end = on ? to : from;
            var brush = (SolidColorBrush)tile.Fill;
            if (brush.IsFrozen) tile.Fill = brush = brush.Clone();
            var ink = tile.Stroke is SolidColorBrush s ? s.Color : Colors.Gray;
            var fill = on ? Color.FromArgb(110, ink.R, ink.G, ink.B) : Color.FromArgb(0, ink.R, ink.G, ink.B);
            if (!Moves)
            {
                Canvas.SetTop(tile, end.Y); tile.Height = end.Height; brush.Color = fill;
                continue;
            }
            // Played in steps, as a sprite is: twelve frames, each tile a frame behind the one before it.
            var delay = TimeSpan.FromMilliseconds(i++ * 30);
            Animation(tile, Canvas.TopProperty, Canvas.GetTop(tile), end.Y, ms, delay);
            Animation(tile, HeightProperty, tile.ActualHeight > 0 ? tile.ActualHeight : tile.Height, end.Height, ms, delay);
            brush.BeginAnimation(SolidColorBrush.ColorProperty, new ColorAnimation(fill, TimeSpan.FromMilliseconds(ms)) { BeginTime = delay });
        }
        if (troveGlow is not null)
        {
            if (Moves) troveGlow.BeginAnimation(OpacityProperty, new DoubleAnimation(on ? 1 : 0, TimeSpan.FromMilliseconds(on ? 220 : 300)));
            else troveGlow.Opacity = on ? 1 : 0;
        }
    }

    static void Animation(UIElement el, DependencyProperty p, double from, double to, int ms, TimeSpan delay)
    {
        var a = new DoubleAnimationUsingKeyFrames { BeginTime = delay, FillBehavior = FillBehavior.HoldEnd };
        const int frames = 12;
        for (var f = 1; f <= frames; f++)
        {
            var t = (double)f / frames;
            var eased = 1 - Math.Pow(1 - t, 3);
            a.KeyFrames.Add(new DiscreteDoubleKeyFrame(from + (to - from) * eased, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(ms * t))));
        }
        el.BeginAnimation(p, a);
    }

    /// <summary>Hover a moment off the door and the stack, and the stack goes (200 ms, Zen's CLOSE_DELAY_MS).</summary>
    void ScheduleTroveClose()
    {
        troveClose ??= new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
        troveClose.Tick -= TroveCloseTick;
        troveClose.Tick += TroveCloseTick;
        troveClose.Stop(); troveClose.Start();
    }

    void TroveCloseTick(object? s, EventArgs e)
    {
        troveClose!.Stop();
        if (LibraryDoor.IsMouseOver || TroveStack.IsMouseOver) return;
        CloseTroveStack();
    }

    void OpenTroveStack()
    {
        if (troveStackOpen || libraryOpen || Side.Visibility != Visibility.Visible || TopLayout) return;
        if (TroveData.Items.Count == 0) { App.Trace("trove stack empty"); return; }
        troveStackOpen = true;
        FillTroveStack();
        TroveStack.Visibility = Visibility.Visible;
        TroveStack.UpdateLayout();
        // The entries rise from below, the lowest first, each 12 ms after the one under it, on a curve that overshoots a little.
        var rows = TroveStack.Children.OfType<FrameworkElement>().ToList();
        for (var i = 0; i < rows.Count; i++)
        {
            var row = rows[rows.Count - 1 - i];
            var slide = (TranslateTransform)row.RenderTransform;
            if (!Moves) { slide.Y = 0; row.Opacity = 1; continue; }
            var delay = TimeSpan.FromMilliseconds(i * 12);
            slide.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(25, 0, TimeSpan.FromMilliseconds(260)) { BeginTime = delay, EasingFunction = new BackEase { Amplitude = 0.35, EasingMode = EasingMode.EaseOut } });
            row.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(220)) { BeginTime = delay });
        }
        MaskTabs(1);
        App.Trace($"trove stack shown {rows.Count}");
    }

    void CloseTroveStack()
    {
        if (!troveStackOpen) return;
        troveStackOpen = false;
        var rows = TroveStack.Children.OfType<FrameworkElement>().ToList();
        if (!Moves) TroveStack.Visibility = Visibility.Collapsed;
        else
        {
            foreach (var row in rows)
            {
                ((TranslateTransform)row.RenderTransform).BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(25, TimeSpan.FromMilliseconds(200)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn } });
                row.BeginAnimation(OpacityProperty, new DoubleAnimation(0, TimeSpan.FromMilliseconds(180)));
            }
        }
        MaskTabs(0, () => { if (!troveStackOpen) TroveStack.Visibility = Visibility.Collapsed; });
        App.Trace("trove stack hidden");
    }

    /// <summary>The tabs fade out from the bottom up as far as the stack reaches, so the two never sit on top of each other (Zen's mask-size transition).</summary>
    void MaskTabs(double to, Action? done = null)
    {
        var from = troveMaskP;
        var start = DateTime.UtcNow;
        const double ms = 300;
        void Apply(double p)
        {
            troveMaskP = p;
            if (p <= 0.001) { TabScroll.OpacityMask = null; return; }
            var h = Math.Max(1, TabScroll.ActualHeight);
            var cover = (TroveStack.ActualHeight + 10) * p;
            const double ramp = 80;
            var solidEnd = Math.Clamp((h - cover - ramp) / h, 0, 1);
            var clearAt = Math.Clamp((h - cover) / h, 0, 1);
            TabScroll.OpacityMask = new LinearGradientBrush(new GradientStopCollection
            {
                new(Colors.Black, 0), new(Colors.Black, solidEnd), new(Colors.Transparent, Math.Max(solidEnd, clearAt)), new(Colors.Transparent, 1),
            }, new Point(0, 0), new Point(0, 1));
        }
        if (!Moves) { Apply(to); done?.Invoke(); return; }
        EventHandler? step = null;
        step = (_, _) =>
        {
            var t = Math.Min(1, (DateTime.UtcNow - start).TotalMilliseconds / ms);
            var eased = 1 - Math.Pow(1 - t, 4); // close to Zen's cubic-bezier(0.22, 1, 0.36, 1)
            Apply(from + (to - from) * eased);
            if (t < 1) return;
            CompositionTarget.Rendering -= step;
            done?.Invoke();
        };
        CompositionTarget.Rendering += step;
    }

    void FillTroveStack()
    {
        TroveStack.Children.Clear();
        // Newest at the bottom, nearest the door.
        foreach (var i in TroveData.Latest(4).Reverse()) TroveStack.Children.Add(TroveRow(i));
    }

    FrameworkElement TroveRow(TroveItem i)
    {
        FrameworkElement thumb;
        if (File.Exists(ThumbOf(i.Id)))
        {
            var img = new BitmapImage();
            img.BeginInit(); img.CacheOption = BitmapCacheOption.OnLoad; img.UriSource = new Uri(ThumbOf(i.Id)); img.DecodePixelWidth = 80; img.EndInit();
            thumb = new Border { Width = 34, Height = 34, CornerRadius = new CornerRadius(8), Background = new ImageBrush(img) { Stretch = Stretch.UniformToFill, AlignmentY = AlignmentY.Top } };
        }
        else
        {
            var glyph = i.Kind switch { TroveKind.File => "\uE8A5", TroveKind.Note => "\uE70B", TroveKind.Image => "\uEB9F", TroveKind.Screenshot => "\uE722", _ => "\uE71B" };
            var face = new TextBlock { Text = glyph, FontFamily = (FontFamily)FindResource("Glyphs"), FontSize = 14, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            face.SetResourceReference(TextBlock.ForegroundProperty, "Ink");
            var b = new Border { Width = 34, Height = 34, CornerRadius = new CornerRadius(8), Child = face };
            b.SetResourceReference(Border.BackgroundProperty, "Row.Wash");
            thumb = b;
        }
        var title = new TextBlock { Text = i.Title.Length > 0 ? i.Title : Address.Pretty(i.Url), FontSize = 12.5, TextTrimming = TextTrimming.CharacterEllipsis };
        title.SetResourceReference(TextBlock.ForegroundProperty, "Ink");
        var sub = new TextBlock { Text = $"{i.Topic} · {Since(i.Added)}", FontSize = 11, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 1, 0, 0) };
        sub.SetResourceReference(TextBlock.ForegroundProperty, "Row.Muted");
        var words = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 4, 0) };
        words.Children.Add(title); words.Children.Add(sub);
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        grid.Children.Add(thumb);
        Grid.SetColumn(words, 1); grid.Children.Add(words);
        var row = new Button
        {
            Content = grid, Height = 50, Padding = new Thickness(8, 0, 8, 0), Margin = new Thickness(0, 4, 0, 0), HorizontalContentAlignment = HorizontalAlignment.Stretch,
            Style = (Style)FindResource("TroveRow"), RenderTransform = new TranslateTransform(0, Moves ? 25 : 0), Opacity = Moves ? 0 : 1, ToolTip = i.Url.Length > 0 ? i.Url : i.Path,
        };
        System.Windows.Automation.AutomationProperties.SetName(row, "Trove: " + title.Text);
        System.Windows.Automation.AutomationProperties.SetAutomationId(row, "TroveRecent");
        var id = i.Id;
        row.Click += (_, _) => { CloseTroveStack(); if (TroveData.Find(id) is { } it) OpenTroveItem(it); };
        return row;
    }

    static string Since(DateTime added)
    {
        var d = DateTime.UtcNow - added.ToUniversalTime();
        return d.TotalMinutes < 1 ? "just now" : d.TotalHours < 1 ? $"{(int)d.TotalMinutes} min ago" : d.TotalDays < 1 ? $"{(int)d.TotalHours} h ago" : d.TotalDays < 2 ? "yesterday" : added.ToLocalTime().ToString("d MMM");
    }

    /// <summary>Something went in: the door hops and glows for a moment, so a save from the right-click menu is seen.</summary>
    void TroveNudge(bool hop = true)
    {
        if (troveStackOpen) FillTroveStack();
        if (!hop || troveGlow is null) return;
        App.Trace("trove nudge");
        if (!Moves) return;
        troveGlow.BeginAnimation(OpacityProperty, new DoubleAnimationUsingKeyFrames
        {
            KeyFrames = { new LinearDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(120))), new LinearDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(520))), new LinearDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(900))) },
        });
        LibraryBadgeDrop.BeginAnimation(TranslateTransform.YProperty, null);
        LibraryHop.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimationUsingKeyFrames
        {
            KeyFrames = { new EasingDoubleKeyFrame(-5, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(140)), new CubicEase { EasingMode = EasingMode.EaseOut }), new EasingDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(420)), new BounceEase { Bounces = 1, Bounciness = 3, EasingMode = EasingMode.EaseOut }) },
        });
    }
}
