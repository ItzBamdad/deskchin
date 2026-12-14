namespace Deskchin.Render;

public enum SymbolKind
{
    /// <summary>The icon is a symbol on a coloured plate. Only the symbol is kept.</summary>
    Plate,
    /// <summary>One even colour: the outline is the symbol.</summary>
    Flat,
    /// <summary>A detailed picture: its light and dark parts are kept.</summary>
    Tone,
}

/// <summary>The recognisable part of an icon, as a coverage map from 0 to 1.</summary>
public sealed class Symbol
{
    public const int Size = 256;
    public required float[] Mask { get; init; }
    public required SymbolKind Kind { get; init; }
    /// <summary>The part of Mask that holds anything: left, top, right, bottom.</summary>
    public required (int L, int T, int R, int B) Bounds { get; init; }

    public static Symbol From(Picture icon)
    {
        var px = Normalise(icon); const int n = Size; const int count = n * n;
        var alpha = new float[count]; var solid = new bool[count];
        for (var i = 0; i < count; i++) { alpha[i] = px[i * 4 + 3]; solid[i] = alpha[i] > .5f; }

        var b = Box(solid, n, n) ?? (0, 0, n, n); int bw = b.R - b.L, bh = b.B - b.T;
        var fill = solid.Count(s => s) / (float)(bw * bh); var aspect = Math.Min(bw, bh) / (float)Math.Max(bw, bh);
        if (fill > .74f && aspect > .9f && OnPlate(px, alpha, solid) is { } plate) return Make(plate, SymbolKind.Plate);

        var lum = new float[count]; var lit = new List<float>(count);
        for (var i = 0; i < count; i++) { lum[i] = .0722f * px[i * 4] + .7152f * px[i * 4 + 1] + .2126f * px[i * 4 + 2]; if (solid[i]) lit.Add(lum[i]); }
        lit.Sort(); float lo = Percentile(lit, .04), hi = Percentile(lit, .96);
        if (hi - lo < .12f) return Make(alpha, SymbolKind.Flat);
        var tone = new float[count];
        for (var i = 0; i < count; i++) tone[i] = (.30f + .70f * MathF.Pow(Math.Clamp((lum[i] - lo) / (hi - lo), 0, 1), .9f)) * alpha[i];
        return Make(tone, SymbolKind.Tone);
    }

    static Symbol Make(float[] mask, SymbolKind kind) => new() { Mask = mask, Kind = kind, Bounds = Box(mask.Select(v => v > .15f).ToArray(), Size, Size) ?? (0, 0, Size, Size) };

    /// <summary>Straight-alpha floats, cropped to the artwork and scaled so it fills 256 x 256.</summary>
    static float[] Normalise(Picture p)
    {
        int w = p.Width, h = p.Height; bool Over(int x, int y, int t) => p.Bgra[(y * w + x) * 4 + 3] > t;
        (int L, int T, int R, int B)? crop = null;
        if (w > 40 && h > 40)
        {   // Explorer draws tiny legacy icons inside a thin frame: ignore the frame
            var inner = new bool[w * h]; int all = 0, kept = 0;
            for (var y = 0; y < h; y++) for (var x = 0; x < w; x++) { if (Over(x, y, 0)) all++; if (x >= 4 && y >= 4 && x < w - 4 && y < h - 4 && Over(x, y, 0)) { kept++; inner[y * w + x] = Over(x, y, 40); } }
            if (Box(inner, w, h) is { } i && (i.R - i.L) * 256 < 100 * w && all > kept) crop = i;
        }
        if (crop is null) { var seen = new bool[w * h]; for (var y = 0; y < h; y++) for (var x = 0; x < w; x++) seen[y * w + x] = Over(x, y, 24); crop = Box(seen, w, h) ?? (0, 0, w, h); }
        var (l, t, r, b) = crop.Value; int cw = r - l, ch = b - t;
        var src = new float[cw * ch * 4];
        for (var y = 0; y < ch; y++) for (var x = 0; x < cw; x++)
        {
            int s = ((y + t) * w + x + l) * 4, d = (y * cw + x) * 4; var a = p.Bgra[s + 3] / 255f;
            for (var c = 0; c < 3; c++) src[d + c] = p.Bgra[s + c] / 255f * a; src[d + 3] = a;
        }
        var k = (double)Size / Math.Max(cw, ch); int dw = Math.Max(1, (int)Math.Round(cw * k)), dh = Math.Max(1, (int)Math.Round(ch * k));
        var fit = Pixels.Resize(src, cw, ch, 4, dw, dh); var o = new float[Size * Size * 4]; int ox = (Size - dw) / 2, oy = (Size - dh) / 2;
        for (var y = 0; y < dh; y++) for (var x = 0; x < dw; x++)
        {
            int s = (y * dw + x) * 4, d = ((y + oy) * Size + x + ox) * 4; var a = Math.Clamp(fit[s + 3], 0, 1); o[d + 3] = a;
            if (a > .002f) for (var c = 0; c < 3; c++) o[d + c] = Math.Clamp(fit[s + c] / a, 0, 1);
        }
        return o;
    }

    /// <summary>Fits the plate's colour (gradients included) from a ring near its edge, then keeps what differs from it.</summary>
    static float[]? OnPlate(float[] px, float[] alpha, bool[] solid)
    {
        const int n = Size; var outer = Pixels.Shrink(solid, n, 9); var inner = Pixels.Shrink(solid, n, 20);
        var ring = Enumerable.Range(0, n * n).Where(i => outer[i] && !inner[i]).ToArray(); if (ring.Length < 200) return null;
        var weight = new double[ring.Length]; Array.Fill(weight, 1); var residual = new double[ring.Length]; double[,] co = new double[3, 3];
        for (var pass = 0; pass < 6; pass++)
        {
            var m = new double[3, 3]; var v = new double[3, 3];
            for (var k = 0; k < ring.Length; k++)
            {
                var i = ring[k]; double[] a = [1, i % n / (double)n, i / n / (double)n]; var q = weight[k] * weight[k];
                for (var r = 0; r < 3; r++) { for (var c = 0; c < 3; c++) { m[r, c] += q * a[r] * a[c]; v[r, c] += q * a[r] * px[i * 4 + c]; } }
            }
            if (!Solve(m, v)) return null; co = v;
            for (var k = 0; k < ring.Length; k++) { residual[k] = Distance(px, ring[k], co); weight[k] = 1 / (1 + Math.Pow(residual[k] / .06, 2)); }
        }
        var sorted = residual.Select(r => (float)r).Order().ToList(); if (Percentile(sorted, .5) >= .07f) return null;

        var inside = Pixels.Shrink(solid, n, 7); var d = new float[n * n]; var strong = new List<float>();
        for (var i = 0; i < d.Length; i++) if (inside[i]) { d[i] = (float)Distance(px, i, co); if (d[i] > .12f) strong.Add(d[i]); }
        if (strong.Count <= 200) return null; strong.Sort(); var top = Percentile(strong, .92); if (top <= .2f) return null;
        for (var i = 0; i < d.Length; i++) d[i] = Pixels.Smooth(d[i], .38f * top, .8f * top) * alpha[i];
        return d;
    }

    static double Distance(float[] px, int i, double[,] co)
    {
        double x = i % Size / (double)Size, y = i / Size / (double)Size, s = 0;
        for (var c = 0; c < 3; c++) { var e = px[i * 4 + c] - (co[0, c] + x * co[1, c] + y * co[2, c]); s += e * e; }
        return Math.Sqrt(s);
    }

    static bool Solve(double[,] m, double[,] v)
    {
        for (var p = 0; p < 3; p++)
        {
            var best = p; for (var r = p + 1; r < 3; r++) if (Math.Abs(m[r, p]) > Math.Abs(m[best, p])) best = r;
            if (Math.Abs(m[best, p]) < 1e-9) return false;
            for (var c = 0; c < 3; c++) { (m[p, c], m[best, c]) = (m[best, c], m[p, c]); (v[p, c], v[best, c]) = (v[best, c], v[p, c]); }
            for (var r = 0; r < 3; r++) if (r != p) { var f = m[r, p] / m[p, p]; for (var c = 0; c < 3; c++) { m[r, c] -= f * m[p, c]; v[r, c] -= f * v[p, c]; } }
        }
        for (var r = 0; r < 3; r++) for (var c = 0; c < 3; c++) v[r, c] /= m[r, r];
        return true;
    }

    static float Percentile(List<float> sorted, double p) => sorted.Count == 0 ? 0 : sorted[(int)Math.Round((sorted.Count - 1) * p)];

    static (int L, int T, int R, int B)? Box(bool[] m, int w, int h)
    {
        int l = w, t = h, r = -1, b = -1;
        for (var y = 0; y < h; y++) for (var x = 0; x < w; x++) if (m[y * w + x]) { l = Math.Min(l, x); r = Math.Max(r, x); t = Math.Min(t, y); b = Math.Max(b, y); }
        return r < 0 ? null : (l, t, r + 1, b + 1);
    }
}
