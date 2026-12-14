using Deskchin.Render;
using SkiaSharp;
using Svg.Skia;
namespace Deskchin.Platforms;

/// <summary>How a wallpaper fills its monitor.</summary>
enum Fit { Fill, Inside, Stretch, Centre, Tile }

/// <summary>Reads picture files, SVG included, and writes PNG.</summary>
static class Images
{
    static readonly SKSamplingOptions Smooth = new(SKCubicResampler.Mitchell), Small = new(SKFilterMode.Linear, SKMipmapMode.Linear);

    /// <summary>A picture file inside a square, centred and never cut. Null when it cannot be read.</summary>
    public static Picture? Square(string path, int size)
    {
        try
        {
            using var surface = SKSurface.Create(new SKImageInfo(size, size, SKColorType.Bgra8888, SKAlphaType.Premul)); var canvas = surface.Canvas; canvas.Clear();
            if (Path.GetExtension(path).ToLowerInvariant() is ".svg" or ".svgz")
            {
                using var svg = new SKSvg(); if (svg.Load(path) is not { } drawing || drawing.CullRect is not { Width: > 0, Height: > 0 } r) return null;
                var k = size / Math.Max(r.Width, r.Height); canvas.Translate((size - r.Width * k) / 2 - r.Left * k, (size - r.Height * k) / 2 - r.Top * k); canvas.Scale(k); canvas.DrawPicture(drawing);
            }
            else
            {
                using var image = Open(path, size); if (image is null) return null;
                var k = (float)size / Math.Max(image.Width, image.Height); float w = image.Width * k, h = image.Height * k;
                canvas.DrawImage(image, new SKRect((size - w) / 2, (size - h) / 2, (size + w) / 2, (size + h) / 2), k < 1 ? Small : Smooth);
            }
            return Take(surface, size, size);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Xml.XmlException or FormatException or InvalidOperationException) { return null; }
    }

    /// <summary>Opens a picture, turned the way the camera meant it. Huge photos are read at a fraction of their size when the format allows it.</summary>
    static SKImage? Open(string path, int wanted)
    {
        using var codec = SKCodec.Create(path); if (codec is null) return null;
        var scale = Math.Min(1f, 2f * wanted / Math.Max(codec.Info.Width, codec.Info.Height)); var at = codec.GetScaledDimensions(scale);
        using var bitmap = new SKBitmap(new SKImageInfo(at.Width, at.Height, SKColorType.Bgra8888, SKAlphaType.Premul)); if (codec.GetPixels(bitmap.Info, bitmap.GetPixels()) is not (SKCodecResult.Success or SKCodecResult.IncompleteInput)) return null;
        if (codec.EncodedOrigin is SKEncodedOrigin.TopLeft or SKEncodedOrigin.Default) { bitmap.SetImmutable(); return SKImage.FromBitmap(bitmap); }
        var turned = codec.EncodedOrigin is SKEncodedOrigin.RightTop or SKEncodedOrigin.LeftBottom; var angle = codec.EncodedOrigin switch { SKEncodedOrigin.RightTop => 90, SKEncodedOrigin.BottomRight => 180, SKEncodedOrigin.LeftBottom => 270, _ => 0 };
        int w = turned ? at.Height : at.Width, h = turned ? at.Width : at.Height; using var surface = SKSurface.Create(new SKImageInfo(w, h, SKColorType.Bgra8888, SKAlphaType.Premul));
        surface.Canvas.Translate(w / 2f, h / 2f); surface.Canvas.RotateDegrees(angle); surface.Canvas.DrawBitmap(bitmap, -at.Width / 2f, -at.Height / 2f); return surface.Snapshot();
    }

    /// <summary>The wallpaper the way the system paints it on one monitor.</summary>
    public static Picture Wallpaper(string? path, Fit fit, uint rgb, int width, int height)
    {
        using var surface = SKSurface.Create(new SKImageInfo(width, height, SKColorType.Bgra8888, SKAlphaType.Premul)); var canvas = surface.Canvas; canvas.Clear(new SKColor(0xff000000 | rgb));
        try
        {
            if (path is not null && Path.GetExtension(path).ToLowerInvariant() is ".svg" or ".svgz") { if (Square(path!, Math.Max(width, height)) is { } s) { using var i = From(s); canvas.DrawImage(i, (width - s.Width) / 2f, (height - s.Height) / 2f); } }
            else if (path is not null && File.Exists(path) && Open(path, fit is Fit.Centre or Fit.Tile ? int.MaxValue / 4 : Math.Max(width, height)) is { } image)
                using (image)
                {
                    if (fit == Fit.Tile) { using var paint = new SKPaint { Shader = image.ToShader(SKShaderTileMode.Repeat, SKShaderTileMode.Repeat) }; canvas.DrawPaint(paint); }
                    else
                    {
                        float kx = (float)width / image.Width, ky = (float)height / image.Height, k = fit switch { Fit.Inside => Math.Min(kx, ky), Fit.Centre => 1, _ => Math.Max(kx, ky) };
                        float w = fit == Fit.Stretch ? width : image.Width * k, h = fit == Fit.Stretch ? height : image.Height * k;
                        canvas.DrawImage(image, new SKRect((width - w) / 2, (height - h) / 2, (width + w) / 2, (height + h) / 2), k < 1 ? Small : Smooth);
                    }
                }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        return Take(surface, width, height);
    }

    static Picture Take(SKSurface surface, int width, int height)
    {
        var px = new byte[width * height * 4]; var to = new SKImageInfo(width, height, SKColorType.Bgra8888, SKAlphaType.Unpremul);
        unsafe { fixed (byte* p = px) surface.ReadPixels(to, (IntPtr)p, width * 4, 0, 0); }
        return new(width, height, px);
    }

    static SKImage From(Picture p) => SKImage.FromPixelCopy(new SKImageInfo(p.Width, p.Height, SKColorType.Bgra8888, SKAlphaType.Unpremul), p.Bgra, p.Width * 4);

    public static void SavePng(Picture p, string path) { using var i = From(p); using var data = i.Encode(SKEncodedImageFormat.Png, 100); using var f = File.Create(path); data.SaveTo(f); }
    /// <summary>A picture file at its own size.</summary>
    public static Picture? Load(string path)
    {
        if (!File.Exists(path)) return null;
        using var codec = SKCodec.Create(path); if (codec is null) return null;
        int w = codec.Info.Width, h = codec.Info.Height; var info = new SKImageInfo(w, h, SKColorType.Bgra8888, SKAlphaType.Unpremul); var px = new byte[w * h * 4];
        unsafe { fixed (byte* p = px) if (codec.GetPixels(info, (IntPtr)p) is not (SKCodecResult.Success or SKCodecResult.IncompleteInput)) return null; }
        return new(w, h, px);
    }
}
