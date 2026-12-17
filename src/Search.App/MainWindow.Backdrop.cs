using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using Search.Core;

namespace Search.App;

/// <summary>
/// Settings › Appearance › New tab background: a picture or an animated GIF behind the empty tab.
/// The chosen file is copied into the data folder, so moving or deleting the original changes nothing.
/// WPF's Image shows only a GIF's first frame, so a GIF's frames are put together here (offsets, disposal,
/// each frame's delay) and played as key frames; they stop while the empty tab is not showing.
/// </summary>
public partial class MainWindow
{
    const string BackdropFile = "newtab-background";
    /// <summary>The most a GIF's put-together frames may take; a bigger one is played smaller.</summary>
    const long GifBudget = 256L * 1024 * 1024;

    static readonly string[] BackdropKinds = [".png", ".jpg", ".jpeg", ".gif", ".bmp", ".webp", ".tif", ".tiff"];

    /// <summary>One decode for every window: the file it was made from, its time, and the frames.</summary>
    static (string Path, DateTime Written, Task<BackdropFrames?> Frames)? backdropCache;

    sealed record BackdropFrames(BitmapSource[] Frames, TimeSpan[] Delays);

    AnimationClock? backdropClock;

    /// <summary>A GIF plays unless Windows' animations are off.</summary>
    static bool GifsPlay => Moves || TestMotion;

    /// <summary>Test runs (whose machine has animations off) can ask the orb, GIFs and the theme wipe to move anyway, to check them.</summary>
    static bool TestMotion => Environment.GetEnvironmentVariable("SEARCH_TEST_MOTION") == "1";
    string? backdropShown;

    void ChooseBackdrop()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = "New tab background",
            Filter = "Pictures and GIFs|" + string.Join(";", BackdropKinds.Select(k => "*" + k)) + "|All files|*.*",
        };
        if (dialog.ShowDialog(this) != true) return;
        SetBackdrop(dialog.FileName);
    }

    /// <summary>Copies the picture in and points the setting at it. Also the test hook (SEARCH_TEST_BACKGROUND).</summary>
    internal void SetBackdrop(string source)
    {
        try
        {
            var ext = Path.GetExtension(source).ToLowerInvariant();
            if (!BackdropKinds.Contains(ext)) ext = ".img";
            var name = BackdropFile + ext;
            var target = Store.File(name);
            // Copy first, under a passing name, so a failed copy leaves the old background as it was.
            var temp = target + ".new";
            File.Copy(source, temp, overwrite: true);
            ClearBackdropFiles(except: null);
            File.Move(temp, target, overwrite: true);
            backdropCache = null;
            Shared.Prefs.Update(d => { d.NewTabBackground = name; d.NewTabBackgroundName = Path.GetFileName(source); });
            App.Trace($"backdrop chosen: {Path.GetFileName(source)} as {name}");
        }
        catch (Exception ex) { App.Log(ex); }
    }

    void ClearBackdrop()
    {
        backdropCache = null;
        Shared.Prefs.Update(d => { d.NewTabBackground = ""; d.NewTabBackgroundName = ""; });
        ClearBackdropFiles(except: null);
        App.Trace("backdrop removed");
    }

    static void ClearBackdropFiles(string? except)
    {
        try
        {
            foreach (var f in Directory.EnumerateFiles(Store.Root, BackdropFile + ".*"))
                if (!f.EndsWith(".new", StringComparison.Ordinal) && f != except)
                    try { File.Delete(f); } catch { /* another window still reading it: it goes next time */ }
        }
        catch (DirectoryNotFoundException) { }
    }

    /// <summary>Shows the chosen background, or none. Called whenever settings change.</summary>
    async void ApplyBackdrop()
    {
        var name = Shared.Prefs.Data.NewTabBackground;
        var path = name.Length > 0 ? Store.File(name) : null;
        if (path is not null && !File.Exists(path)) path = null;
        if (path == backdropShown && (path is null || backdropCache?.Path == path)) return;
        backdropShown = path;
        StopBackdrop();
        if (path is null)
        {
            Backdrop.Source = null;
            Backdrop.Visibility = Visibility.Collapsed;
            return;
        }
        var frames = await LoadBackdrop(path);
        if (backdropShown != path) return; // changed again while it loaded
        if (frames is null) { Backdrop.Visibility = Visibility.Collapsed; return; }
        Backdrop.Source = frames.Frames[0];
        Backdrop.Visibility = Visibility.Visible;
        if (frames.Frames.Length > 1 && GifsPlay)
        {
            var anim = new ObjectAnimationUsingKeyFrames { RepeatBehavior = RepeatBehavior.Forever };
            var at = TimeSpan.Zero;
            for (var i = 0; i < frames.Frames.Length; i++)
            {
                anim.KeyFrames.Add(new DiscreteObjectKeyFrame(frames.Frames[i], KeyTime.FromTimeSpan(at)));
                at += frames.Delays[i];
            }
            anim.Duration = at;
            anim.Freeze();
            backdropClock = anim.CreateClock();
            Backdrop.ApplyAnimationClock(System.Windows.Controls.Image.SourceProperty, backdropClock);
            if (!Blank.IsVisible) backdropClock.Controller?.Pause();
        }
        App.Trace($"backdrop shown: {frames.Frames.Length} frame(s), {frames.Frames[0].PixelWidth}x{frames.Frames[0].PixelHeight}{(frames.Frames.Length > 1 && !GifsPlay ? ", held still: animations are off" : "")}");
    }

    void StopBackdrop()
    {
        if (backdropClock is null) return;
        Backdrop.ApplyAnimationClock(System.Windows.Controls.Image.SourceProperty, null);
        backdropClock = null;
    }

    /// <summary>The GIF plays only while the empty tab shows.</summary>
    void InitBackdrop()
    {
        Blank.IsVisibleChanged += (_, _) =>
        {
            if (backdropClock?.Controller is not { } c) return;
            if (Blank.IsVisible) c.Resume(); else c.Pause();
        };
        // Test runs pick the picture without the file dialog.
        if (Environment.GetEnvironmentVariable("SEARCH_TEST_BACKGROUND") is { Length: > 0 } test && File.Exists(test)
            && Shared.Prefs.Data.NewTabBackgroundName != Path.GetFileName(test))
            SetBackdrop(test);
        ApplyBackdrop();
    }

    /// <summary>Rounded as the card is, so the picture's corners don't stick out of it.</summary>
    void Backdrop_SizeChanged(object sender, SizeChangedEventArgs e) =>
        Backdrop.Clip = new RectangleGeometry(new Rect(0, 0, Backdrop.ActualWidth, Backdrop.ActualHeight), 10, 10);

    static Task<BackdropFrames?> LoadBackdrop(string path)
    {
        var written = File.GetLastWriteTimeUtc(path);
        if (backdropCache is { } c && c.Path == path && c.Written == written) return c.Frames;
        // Decoded on a thread of its own: a long GIF takes a moment and the window shouldn't wait.
        var done = new TaskCompletionSource<BackdropFrames?>();
        var thread = new Thread(() =>
        {
            try { done.SetResult(Decode(path)); }
            catch (Exception ex) { App.Log(ex); done.SetResult(null); }
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        backdropCache = (path, written, done.Task);
        return done.Task;
    }

    static BackdropFrames? Decode(string path)
    {
        var bytes = File.ReadAllBytes(path);
        using var stream = new MemoryStream(bytes);
        var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        if (decoder is GifBitmapDecoder gif && gif.Frames.Count > 1) return Gif(gif);
        var still = new BitmapImage();
        still.BeginInit();
        still.StreamSource = new MemoryStream(bytes);
        still.CacheOption = BitmapCacheOption.OnLoad;
        still.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
        // A camera picture can be huge; a 4K screen needs no more than this.
        if (decoder.Frames[0].PixelWidth > 3840) still.DecodePixelWidth = 3840;
        still.EndInit();
        still.Freeze();
        return new BackdropFrames([still], [TimeSpan.Zero]);
    }

    static T? Query<T>(BitmapMetadata? meta, string query) where T : struct
    {
        try { return meta?.GetQuery(query) is { } v ? (T)Convert.ChangeType(v, typeof(T)) : null; } catch { return null; }
    }

    /// <summary>A GIF's frames put together as a browser shows them: each drawn at its offset over what the last left.</summary>
    static BackdropFrames Gif(GifBitmapDecoder gif)
    {
        var first = gif.Frames[0];
        var meta = gif.Metadata as BitmapMetadata;
        int w = Query<ushort>(meta, "/logscrdesc/Width") ?? first.PixelWidth;
        int h = Query<ushort>(meta, "/logscrdesc/Height") ?? first.PixelHeight;
        if (w <= 0 || h <= 0) { w = first.PixelWidth; h = first.PixelHeight; }
        var count = gif.Frames.Count;
        var scale = Math.Min(1.0, Math.Sqrt(GifBudget / (4.0 * w * h * count)));
        int sw = Math.Max(1, (int)(w * scale)), sh = Math.Max(1, (int)(h * scale));
        var frames = new BitmapSource[count];
        var delays = new TimeSpan[count];
        var canvas = new RenderTargetBitmap(sw, sh, 96, 96, PixelFormats.Pbgra32);
        BitmapSource? restore = null;
        for (var i = 0; i < count; i++)
        {
            var frame = gif.Frames[i];
            var fm = frame.Metadata as BitmapMetadata;
            var left = Query<ushort>(fm, "/imgdesc/Left") ?? 0;
            var top = Query<ushort>(fm, "/imgdesc/Top") ?? 0;
            var fw = Query<ushort>(fm, "/imgdesc/Width") ?? (ushort)frame.PixelWidth;
            var fh = Query<ushort>(fm, "/imgdesc/Height") ?? (ushort)frame.PixelHeight;
            var disposal = Query<byte>(fm, "/grctlext/Disposal") ?? 0;
            var delay = Query<ushort>(fm, "/grctlext/Delay") ?? 10;
            // As browsers do: a delay under 2 hundredths is played as a tenth of a second.
            delays[i] = TimeSpan.FromMilliseconds((delay < 2 ? 10 : delay) * 10);
            var before = disposal == 3 ? Snapshot(canvas) : null;
            var area = new Rect(left * scale, top * scale, fw * scale, fh * scale);
            var visual = new DrawingVisual();
            using (var dc = visual.RenderOpen()) dc.DrawImage(frame, area);
            canvas.Render(visual);
            frames[i] = Snapshot(canvas);
            // What the next frame is drawn over: as it is (0, 1), the area cleared (2), or as it was before (3).
            if (disposal == 2)
            {
                var next = new RenderTargetBitmap(sw, sh, 96, 96, PixelFormats.Pbgra32);
                var clear = new DrawingVisual();
                using (var dc = clear.RenderOpen())
                {
                    dc.PushClip(new CombinedGeometry(GeometryCombineMode.Exclude, new RectangleGeometry(new Rect(0, 0, sw, sh)), new RectangleGeometry(area)));
                    dc.DrawImage(frames[i], new Rect(0, 0, sw, sh));
                    dc.Pop();
                }
                next.Render(clear);
                canvas = next;
            }
            else if (disposal == 3 && (restore = before) is not null)
            {
                var next = new RenderTargetBitmap(sw, sh, 96, 96, PixelFormats.Pbgra32);
                var back = new DrawingVisual();
                using (var dc = back.RenderOpen()) dc.DrawImage(restore, new Rect(0, 0, sw, sh));
                next.Render(back);
                canvas = next;
            }
        }
        return new BackdropFrames(frames, delays);
    }

    static BitmapSource Snapshot(BitmapSource source)
    {
        var copy = new WriteableBitmap(source);
        copy.Freeze();
        return copy;
    }
}
