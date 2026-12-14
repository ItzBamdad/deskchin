namespace Deskchin.Render;

/// <summary>Glass is clear and light, like iPhone's Clear icons. Graphite is smoked glass, minimal and dark.</summary>
public enum IconLook { Glass, Graphite }

/// <summary>The wallpaper, blurred once and shared by every tile that sits on it.</summary>
public sealed class Backdrop
{
    readonly float[] _rgb; readonly int _w, _h; readonly float _k;

    /// <param name="wallpaper">The monitor exactly as Windows draws it, without icons.</param>
    /// <param name="iconSize">Desktop icon size in pixels; the blur follows it.</param>
    public Backdrop(Picture wallpaper, double iconSize)
    {
        _k = wallpaper.Width >= 800 ? .5f : 1; var f = (int)(1 / _k);              // half size is plenty for a blurred picture
        _w = Math.Max(2, wallpaper.Width / f); _h = Math.Max(2, wallpaper.Height / f); _rgb = new float[_w * _h * 3];
        for (var y = 0; y < _h; y++) for (var x = 0; x < _w; x++) for (var c = 0; c < 3; c++)
        {
            var s = 0f; for (var j = 0; j < f; j++) for (var i = 0; i < f; i++) s += wallpaper.Bgra[(Math.Min(y * f + j, wallpaper.Height - 1) * wallpaper.Width + Math.Min(x * f + i, wallpaper.Width - 1)) * 4 + c];
            _rgb[(y * _w + x) * 3 + c] = s / (f * f * 255);
        }
        Pixels.Blur(_rgb, _w, _h, 3, iconSize * .095 * _k);
    }

    internal void Sample(double x, double y, Span<float> bgr)
    {
        x = Math.Clamp(x * _k - .5, 0, _w - 1.001); y = Math.Clamp(y * _k - .5, 0, _h - 1.001); int i = (int)x, j = (int)y; float u = (float)x - i, v = (float)y - j;
        for (var c = 0; c < 3; c++)
        {
            float a = _rgb[(j * _w + i) * 3 + c], b = _rgb[(j * _w + i + 1) * 3 + c], d = _rgb[((j + 1) * _w + i) * 3 + c], e = _rgb[((j + 1) * _w + i + 1) * 3 + c];
            bgr[c] = (a * (1 - u) + b * u) * (1 - v) + (d * (1 - u) + e * u) * v;
        }
    }
}

public static class Glass
{
    const float TileShare = .92f;
    static readonly float[] SmokeTint = [.072f, .060f, .055f], SmokeInk = [.85f, .82f, .80f];

    /// <summary>
    /// Draws the icon as a glass tile, <paramref name="n"/> pixels square. The tile shows the wallpaper behind the
    /// desktop square that starts at (<paramref name="left"/>, <paramref name="top"/>) and is <paramref name="span"/> wide.
    /// </summary>
    public static Picture Tile(Symbol symbol, int n, IconLook look, Backdrop back, double left, double top, double span)
    {
        var clear = look == IconLook.Glass; var r = n * TileShare / 2; var o = new byte[n * n * 4];
        var mask = Fit(symbol, n, n * TileShare * (symbol.Kind == SymbolKind.Tone ? .66 : .60));
        var shade = Shift(mask, n, Math.Max(1, n / 60)); Pixels.Blur(shade, n, n, 1, n * .02);
        float rimAt = Math.Max(.45f, .9f * n / 96), rimWide = Math.Max(.55f, 1.15f * n / 96); Span<float> g = stackalloc float[3];

        for (var y = 0; y < n; y++) for (var x = 0; x < n; x++)
        {
            float u = (x + .5f - n / 2f) / r, v = (y + .5f - n / 2f) / r; var f = Edge(u, v);
            var cover = Math.Clamp((1 - f) * r + .5f, 0, 1); var shadow = (clear ? .26f : .36f) * Pixels.Smooth(1.09f - Edge(u, v - .05f), 0, .16f);
            var alpha = cover + shadow * (1 - cover); if (alpha < .004f) continue;

            var k = 1 - .34f * Pixels.Smooth(f, .55f, 1);                          // a lens: near the edge the wallpaper bends inwards
            back.Sample(left + span * (.5 + u * k * TileShare / 2), top + span * (.5 + v * k * TileShare / 2), g);
            var lum = .0722f * g[0] + .7152f * g[1] + .2126f * g[2]; var fall = 1 - (v + 1) / 2;
            var rim = MathF.Exp(-MathF.Pow(((1 - f) * r - rimAt) / rimWide, 2)) * (MathF.Pow(Math.Abs((u + v) / 1.6f), 1.4f) * .9f + .16f) * (clear ? .85f : .5f);
            var i = y * n + x; var ink = mask[i] * (clear ? .97f : .92f);
            for (var c = 0; c < 3; c++)
            {
                var p = lum + (g[c] - lum) * (clear ? 1.35f : .75f);
                p = clear ? p * .74f + .26f + .07f * fall : p * .34f + SmokeTint[c] + .035f * fall;
                p = p * (1 - rim) + rim; p *= 1 - (clear ? .22f : .35f) * shade[i];
                p = p * (1 - ink) + (clear ? 1 : SmokeInk[c]) * ink;
                o[i * 4 + c] = (byte)Math.Round(Math.Clamp(p * cover / alpha, 0, 1) * 255);
            }
            o[i * 4 + 3] = (byte)Math.Round(Math.Min(1, alpha) * 255);
        }
        return new(n, n, o);
    }

    static float Edge(float u, float v) => MathF.Pow(MathF.Pow(Math.Abs(u), 5) + MathF.Pow(Math.Abs(v), 5), .2f);   // the same squircle as the logo

    static float[] Fit(Symbol s, int n, double side)
    {
        var (l, t, r, b) = s.Bounds; int w = r - l, h = b - t; var src = new float[w * h];
        for (var y = 0; y < h; y++) Array.Copy(s.Mask, (y + t) * Symbol.Size + l, src, y * w, w);
        var k = side / Math.Max(w, h); int dw = Math.Max(1, (int)Math.Round(w * k)), dh = Math.Max(1, (int)Math.Round(h * k));
        var fit = Pixels.Resize(src, w, h, 1, dw, dh); var o = new float[n * n]; int ox = (n - dw) / 2, oy = (n - dh) / 2;
        for (var y = 0; y < dh; y++) for (var x = 0; x < dw; x++) o[(y + oy) * n + x + ox] = Math.Clamp(fit[y * dw + x], 0, 1);
        return o;
    }

    static float[] Shift(float[] m, int n, int down) { var o = new float[m.Length]; Array.Copy(m, 0, o, down * n, m.Length - down * n); return o; }
}
