namespace Deskchin.Render;

/// <summary>A picture as straight-alpha BGRA bytes, top row first.</summary>
public sealed record Picture(int Width, int Height, byte[] Bgra)
{
    /// <summary>
    /// Windows hands out icon bitmaps as premultiplied or straight alpha without saying which, and very old
    /// icons have no alpha at all. Works out which one this is and returns straight alpha.
    /// </summary>
    public static Picture FromShell(int width, int height, byte[] bgra)
    {
        bool anyAlpha = false, straight = false;
        for (var i = 0; i < bgra.Length; i += 4)
        {
            var a = bgra[i + 3]; if (a > 0) anyAlpha = true;
            if (bgra[i] > a || bgra[i + 1] > a || bgra[i + 2] > a) straight = true;
        }
        var o = (byte[])bgra.Clone();
        if (!anyAlpha) { for (var i = 3; i < o.Length; i += 4) o[i] = 255; }
        else if (!straight)
            for (var i = 0; i < o.Length; i += 4)
                if (o[i + 3] is > 0 and < 255 and var a) for (var c = 0; c < 3; c++) o[i + c] = (byte)Math.Min(255, (o[i + c] * 255 + a / 2) / a);
        return new(width, height, o);
    }

    public Picture Resize(int width, int height)
    {
        if (width == Width && height == Height) return this;
        var px = new float[Bgra.Length];                                                             // premultiplied, or see-through pixels would tint the edges
        for (var i = 0; i < px.Length; i += 4) { var a = Bgra[i + 3] / 255f; for (var c = 0; c < 3; c++) px[i + c] = Bgra[i + c] * a; px[i + 3] = Bgra[i + 3]; }
        var r = Pixels.Resize(px, Width, Height, 4, width, height); var o = new byte[r.Length];
        for (var i = 0; i < r.Length; i += 4) { var a = Math.Clamp(r[i + 3], 0, 255); o[i + 3] = (byte)(a + .5f); if (a > .5f) for (var c = 0; c < 3; c++) o[i + c] = (byte)Math.Clamp(r[i + c] * 255 / a + .5f, 0, 255); }
        return new(width, height, o);
    }
}

static class Pixels
{
    public static float Smooth(float x, float a, float b) { var t = Math.Clamp((x - a) / (b - a), 0f, 1f); return t * t * (3 - 2 * t); }

    /// <summary>Lanczos-3 resize of an interleaved float image. Shrinking averages, so small icons stay clean.</summary>
    public static float[] Resize(float[] src, int w, int h, int channels, int dw, int dh)
    {
        if (w == dw && h == dh) return (float[])src.Clone();
        var mid = new float[dw * h * channels]; var x = Weights(w, dw);
        for (var j = 0; j < h; j++) for (var i = 0; i < dw; i++) { var (from, k) = x[i]; for (var c = 0; c < channels; c++) { var s = 0f; for (var n = 0; n < k.Length; n++) s += k[n] * src[(j * w + Math.Clamp(from + n, 0, w - 1)) * channels + c]; mid[(j * dw + i) * channels + c] = s; } }
        var dst = new float[dw * dh * channels]; var y = Weights(h, dh);
        for (var j = 0; j < dh; j++) { var (from, k) = y[j]; for (var i = 0; i < dw; i++) for (var c = 0; c < channels; c++) { var s = 0f; for (var n = 0; n < k.Length; n++) s += k[n] * mid[(Math.Clamp(from + n, 0, h - 1) * dw + i) * channels + c]; dst[(j * dw + i) * channels + c] = s; } }
        return dst;
    }

    static (int From, float[] Weights)[] Weights(int from, int to)
    {
        var scale = (double)from / to; var support = 3 * Math.Max(1, scale); var all = new (int, float[])[to];
        for (var i = 0; i < to; i++)
        {
            var centre = (i + .5) * scale - .5; var first = (int)Math.Ceiling(centre - support); var last = (int)Math.Floor(centre + support);
            var k = new float[last - first + 1]; double sum = 0;
            for (var n = first; n <= last; n++) { var t = (n - centre) / Math.Max(1, scale); var v = t == 0 ? 1 : Math.Abs(t) >= 3 ? 0 : 3 * Math.Sin(Math.PI * t) * Math.Sin(Math.PI * t / 3) / (Math.PI * Math.PI * t * t); k[n - first] = (float)v; sum += v; }
            for (var n = 0; n < k.Length; n++) k[n] = (float)(k[n] / sum);
            all[i] = (first, k);
        }
        return all;
    }

    /// <summary>Three box blurs, which is close to a Gaussian and costs the same at any radius.</summary>
    public static void Blur(float[] px, int w, int h, int channels, double sigma)
    {
        var r = (int)Math.Round((Math.Sqrt(4 * sigma * sigma + 1) - 1) / 2); if (r < 1) return;
        var line = new float[Math.Max(w, h) * channels];
        for (var pass = 0; pass < 3; pass++)
        {
            for (var y = 0; y < h; y++) Box(px, y * w * channels, channels, w, channels, r, line);
            for (var x = 0; x < w; x++) Box(px, x * channels, w * channels, h, channels, r, line);
        }
    }

    static void Box(float[] px, int start, int step, int n, int channels, int r, float[] line)
    {
        for (var c = 0; c < channels; c++)
        {
            double sum = 0; float At(int i) => px[start + Math.Clamp(i, 0, n - 1) * step + c];
            for (var i = -r; i <= r; i++) sum += At(i);
            for (var i = 0; i < n; i++) { line[i] = (float)(sum / (2 * r + 1)); sum += At(i + r + 1) - At(i - r); }
            for (var i = 0; i < n; i++) px[start + i * step + c] = line[i];
        }
    }

    /// <summary>Pulls a mask in by r pixels. Outside the picture counts as empty.</summary>
    public static bool[] Shrink(bool[] m, int size, int r)
    {
        var t = new bool[m.Length]; var o = new bool[m.Length];
        for (var y = 0; y < size; y++) { var run = 0; for (var x = 0; x < size + r; x++) { run = x < size && m[y * size + x] ? run + 1 : 0; if (x >= r && run >= 2 * r + 1) t[y * size + x - r] = true; } }
        for (var x = 0; x < size; x++) { var run = 0; for (var y = 0; y < size + r; y++) { run = y < size && t[y * size + x] ? run + 1 : 0; if (y >= r && run >= 2 * r + 1) o[(y - r) * size + x] = true; } }
        return o;
    }
}
