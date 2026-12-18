using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Search.App;

/// <summary>
/// The empty tab's mark: a ball of 1-bit dots whose surface moves like cloth, in the "thinking" state of
/// Fabric Kit's Ripple (fabrickit.org/docs/ripple), drawn natively. Two creases chase each other across the
/// ball: dots bunch into a fold and spread out behind it, lit on one side and shaded on the other. Each dot
/// is on or off; brightness comes from how many are on, through an 8×8 ordered pattern fixed to the surface,
/// so the pattern turns with the ball. It takes the theme's ink and tint; unlit dots are left out, so there is no disc around it.
/// </summary>
public sealed class RippleOrb : FrameworkElement
{
    // Ripple's numbers for "thinking": one fold, one chasing it, at pace 0.85, the ball turning at 0.26 rad/s.
    const double Radius = 0.43, Angle = 0.55, Pace = 0.85, Spin = 0.26, Tilt = 0.4, Lap = 3.2;
    static readonly double Ax = Math.Cos(Angle), Ay = Math.Sin(Angle);
    // Lit from above and a little to the left, so the top is bright and the underside thins to a sparse halftone.
    static readonly (double X, double Y, double Z) Light = Norm(-0.35, -0.7, 0.6);
    static readonly double[] Bayer = MakeBayer();

    (double X, double Y, double Z, double Th)[] dots = [];
    int dotsFor = -1;
    WriteableBitmap? bitmap;
    uint[] pixels = [];
    double run = 0.6, spin = 0.4, time;
    DateTime last;
    bool running;

    /// <summary>Held still: animations are off. One frame is drawn and kept.</summary>
    public bool Still { get; set; }

    /// <summary>Animation speed, 1 is normal.</summary>
    public double Speed { get; set; } = 1;

    public RippleOrb()
    {
        IsHitTestVisible = false;
        Loaded += (_, _) => Start();
        Unloaded += (_, _) => Stop();
        IsVisibleChanged += (_, _) => { if (IsVisible) Start(); else Stop(); };
    }

    static (double, double, double) Norm(double x, double y, double z)
    {
        var l = Math.Sqrt(x * x + y * y + z * z);
        return (x / l, y / l, z / l);
    }

    /// <summary>An 8×8 Bayer matrix from the 2×2 one, row-major, each value centred in its 64th.</summary>
    static double[] MakeBayer()
    {
        int[] b = [0, 2, 3, 1];
        var m = new double[64];
        for (var y = 0; y < 8; y++)
            for (var x = 0; x < 8; x++)
            {
                var v = 0;
                for (var k = 0; k < 3; k++) v += b[((y >> k) & 1) * 2 + ((x >> k) & 1)] << (2 * (2 - k));
                m[y * 8 + x] = (v + 0.5) / 64;
            }
        return m;
    }

    /// <summary>How many dots for a ball this many pixels across: denser when small, as Ripple tunes it.</summary>
    /// Past 64 px the dots stay a coarse halftone (bigger dots, fewer of them), as the new tab's mark wants.
    static int DotsFor(double size) => size <= 32 ? (int)Math.Round(size * size * 1.6)
        : size <= 64 ? (int)Math.Round(size * size * 0.6)
        : Math.Min(6400, (int)Math.Round(size * size * 0.25));

    /// <summary>A Fibonacci sphere; each dot's threshold from its longitude and latitude, so it stays with the dot.</summary>
    static (double, double, double, double)[] Sphere(int n)
    {
        var golden = Math.PI * (3 - Math.Sqrt(5));
        int cols = (int)Math.Round(Math.Sqrt(n) * 2), rows = (int)Math.Round(Math.Sqrt(n));
        var points = new (double, double, double, double)[n];
        for (var i = 0; i < n; i++)
        {
            var y = 1 - 2.0 * (i + 0.5) / n;
            var r = Math.Sqrt(1 - y * y);
            var a = golden * i;
            double x = Math.Cos(a) * r, z = Math.Sin(a) * r;
            var u = (int)Math.Floor((Math.Atan2(z, x) / (2 * Math.PI) + 0.5) * cols);
            var v = (int)Math.Floor((Math.Asin(y) / Math.PI + 0.5) * rows);
            points[i] = (x, y, z, 0.03 + 0.94 * Bayer[(v & 7) * 8 + (u & 7)]);
        }
        return points;
    }

    /// <summary>A crease's place across the face: it crosses, then wraps round to start again.</summary>
    static double Across(double s) => ((s % Lap) + Lap) % Lap - Lap / 2;

    void Start()
    {
        if (running || !IsLoaded || !IsVisible) return;
        if (Still) { InvalidateVisual(); return; }
        running = true;
        last = DateTime.UtcNow;
        CompositionTarget.Rendering += Frame;
    }

    void Stop()
    {
        if (!running) return;
        running = false;
        CompositionTarget.Rendering -= Frame;
    }

    void Frame(object? sender, EventArgs e)
    {
        if (Still) { Stop(); InvalidateVisual(); return; }
        var now = DateTime.UtcNow;
        var dt = (now - last).TotalSeconds;
        if (dt < 1 / 62.0) return;
        last = now;
        dt = Math.Min(dt, 1 / 20.0) * Speed;
        time += dt;
        run += dt * Pace;
        spin += dt * Spin;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext dc)
    {
        var size = Math.Min(ActualWidth, ActualHeight);
        if (size <= 0) return;
        var dpi = VisualTreeHelper.GetDpi(this);
        var px = (int)Math.Ceiling(size * dpi.DpiScaleX);
        if (bitmap is null || bitmap.PixelWidth != px)
        {
            bitmap = new WriteableBitmap(px, px, 96 * dpi.DpiScaleX, 96 * dpi.DpiScaleX, PixelFormats.Pbgra32, null);
            pixels = new uint[px * px];
        }
        var n = DotsFor(size);
        if (n != dotsFor) { dots = Sphere(n); dotsFor = n; }
        Paint(px, size, dpi.DpiScaleX);
        bitmap.WritePixels(new Int32Rect(0, 0, px, px), pixels, px * 4, 0);
        dc.DrawImage(bitmap, new Rect((ActualWidth - size) / 2, (ActualHeight - size) / 2, size, size));
    }

    /// <summary>
    /// The dots' colour follows the theme: the page's ink in a dark window, Ripple's grey (#737373) in a light one,
    /// each leaning toward the theme's tint so the orb sits in the same colour as the window around it.
    /// </summary>
    Color Ink()
    {
        var ink = TryFindResource("Ink.Color") is Color c ? c : Colors.Black;
        var dark = ink.R + ink.G + ink.B > 3 * 128;
        var baseColour = dark ? ink : Color.FromRgb(0x73, 0x73, 0x73);
        if (Palette.Tint is not { } t) return baseColour;
        var lean = dark ? 0.16 : 0.30;
        byte M(byte a, byte b) => (byte)Math.Round(a * (1 - lean) + b * lean);
        return Color.FromRgb(M(baseColour.R, t.R), M(baseColour.G, t.G), M(baseColour.B, t.B));
    }

    void Paint(int px, double size, double scale)
    {
        Array.Clear(pixels);
        var ink = Ink();
        var spacing = size * Radius * Math.Sqrt(4 * Math.PI / dots.Length);
        var r = Math.Max(0.45 / scale, spacing * 0.28) * scale; // in device pixels
        var c = px / 2.0;
        var big = size * Radius * scale;
        var (sinS, cosS) = Math.SinCos(spin);
        var (sinT, cosT) = Math.SinCos(Tilt);
        Span<(double At, double Depth, double Width)> creases = [(Across(run), 1.0, 0.20), (Across(run + Lap / 2), 0.85, 0.17)];
        foreach (var (x0, y0, z0, th) in dots)
        {
            // Turn about the upright axis, then tilt toward the viewer; the far side is hidden.
            var x1 = x0 * cosS + z0 * sinS;
            var z1 = -x0 * sinS + z0 * cosS;
            var y2 = y0 * cosT - z1 * sinT;
            var z2 = y0 * sinT + z1 * cosT;
            var x2 = x1;
            if (z2 < 0.02) continue;
            var across = x2 * Ax + y2 * Ay;
            var along = -x2 * Ay + y2 * Ax;
            double lift = 0, slope = 0, pull = 0;
            foreach (var (at, depth, width) in creases)
            {
                var dd = (across - at - 0.08 * Math.Sin(along * 3.2 + time * 0.9)) / width;
                var bump = Math.Exp(-dd * dd);
                lift += depth * 0.07 * bump;
                slope += depth * -1.8 * dd * bump;
                pull += depth * -dd * bump * width * 0.35;
            }
            var (nx, ny, nz) = Norm(x2 - Ax * slope * 1.3, y2 - Ay * slope * 1.3, z2);
            var lit = Math.Max(0, nx * Light.X + ny * Light.Y + nz * Light.Z) * (0.45 + 0.55 * Math.Pow(z2, 0.7));
            // A floor of light keeps the underside's sparse dots, so the ball stays round against the ground.
            lit = Math.Min(0.98, Math.Max(lit * 1.02 + lift * 1.2, 0.2 * Math.Sqrt(z2)));
            x2 += Ax * pull;
            y2 += Ay * pull;
            var k = 1 + lift;
            // Only the lit dots are drawn: an unlit one would ring the ball with a faint disc (the halo).
            if (lit > th) Dot(px, c + x2 * big * k, c + y2 * big * k, r, ink, 0.9);
        }
    }

    /// <summary>A round dot, its edge smoothed over one pixel, laid over what is there.</summary>
    void Dot(int px, double cx, double cy, double r, Color ink, double alpha)
    {
        int x0 = Math.Max(0, (int)Math.Floor(cx - r - 1)), x1 = Math.Min(px - 1, (int)Math.Ceiling(cx + r + 1));
        int y0 = Math.Max(0, (int)Math.Floor(cy - r - 1)), y1 = Math.Min(px - 1, (int)Math.Ceiling(cy + r + 1));
        for (var y = y0; y <= y1; y++)
            for (var x = x0; x <= x1; x++)
            {
                double dx = x + 0.5 - cx, dy = y + 0.5 - cy;
                // Coverage of the pixel; a dot narrower than a pixel spreads its area as a lighter pixel.
                var cover = Math.Clamp(r + 0.5 - Math.Sqrt(dx * dx + dy * dy), 0, 1);
                if (r < 0.5) cover *= r * 2;
                if (cover <= 0) continue;
                var a = alpha * cover;
                ref var p = ref pixels[y * px + x];
                // Pbgra "over": src premultiplied plus dst times what the source lets through.
                var keep = 1 - a;
                uint da = p >> 24, dr = (p >> 16) & 255, dg = (p >> 8) & 255, db = p & 255;
                var na = (uint)Math.Round(a * 255 + da * keep);
                var nr = (uint)Math.Round(ink.R * a + dr * keep);
                var ng = (uint)Math.Round(ink.G * a + dg * keep);
                var nb = (uint)Math.Round(ink.B * a + db * keep);
                p = (na << 24) | (nr << 16) | (ng << 8) | nb;
            }
    }
}
