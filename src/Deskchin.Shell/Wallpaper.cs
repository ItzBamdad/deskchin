using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Deskchin.Render;
using Deskchin.Shared;
namespace Deskchin.Shell;

/// <summary>Rebuilds a monitor's wallpaper the way Windows paints it: fill, fit, stretch, tile, centre or span.</summary>
public static class Wallpaper
{
    /// <summary>The stamp changes whenever the wallpaper does, so the app can tell that glass icons need redrawing.</summary>
    public static (Picture Picture, string Stamp) Read(Screen on)
    {
        var screen = on.Bounds;
        string? file = null; var position = 4; uint color = 0; var monitor = new Rect { Right = screen.Width, Bottom = screen.Height }; var all = monitor;
        try
        {
            var w = (IDesktopWallpaper)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("C2CF3110-460E-4FC1-B9D0-8A1C0C9CC4BD"))!)!;
            w.GetPosition(out position); w.GetBackgroundColor(out color); w.GetMonitorDevicePathCount(out var count); string? main = null; var first = true;
            for (uint i = 0; i < count; i++)
            {
                if (w.GetMonitorDevicePathAt(i, out var p) < 0) continue;
                var id = Take(p); if (id.Length == 0 || w.GetMonitorRECT(id, out var r) != 0) continue;
                if (r.Left == on.Corner.X && r.Top == on.Corner.Y) { main = id; monitor = r; }
                all = first ? r : new Rect { Left = Math.Min(all.Left, r.Left), Top = Math.Min(all.Top, r.Top), Right = Math.Max(all.Right, r.Right), Bottom = Math.Max(all.Bottom, r.Bottom) };
                first = false;
            }
            if (w.GetWallpaper(main, out var f) >= 0) file = Take(f);
        }
        catch (Exception e) when (e is COMException or InvalidCastException) { }

        var cache = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Microsoft\Windows\Themes\TranscodedWallpaper");
        var image = Open(file); var used = file; if (image is null) { image = Open(cache); used = cache; }
        var stamp = image is null ? $"color:{color:x}" : $"{used}|{File.GetLastWriteTimeUtc(used!).Ticks}|{position}|{screen.Width}x{screen.Height}";
        return (Compose(image, position, color, screen.Width, screen.Height, position == 5 ? all : monitor, monitor), stamp);
    }

    static string Take(IntPtr p) { var s = Marshal.PtrToStringUni(p) ?? ""; Marshal.FreeCoTaskMem(p); return s; }

    static BitmapSource? Open(string? file)
    {
        if (string.IsNullOrEmpty(file) || !File.Exists(file)) return null;
        try
        {
            using var s = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            var f = BitmapFrame.Create(s, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad); f.Freeze(); return f;
        }
        catch (Exception e) when (e is NotSupportedException or IOException or UnauthorizedAccessException or FileFormatException or ArgumentException) { return null; }
    }

    internal static Picture Compose(BitmapSource? image, int position, uint color, int width, int height, Rect area, Rect monitor)
    {
        var v = new DrawingVisual(); RenderOptions.SetBitmapScalingMode(v, BitmapScalingMode.HighQuality); var whole = new System.Windows.Rect(0, 0, width, height);
        using (var dc = v.RenderOpen())
        {
            dc.DrawRectangle(new SolidColorBrush(Color.FromRgb((byte)color, (byte)(color >> 8), (byte)(color >> 16))), null, whole);
            if (image is not null && position == 1)
                dc.DrawRectangle(new ImageBrush(image) { TileMode = TileMode.Tile, ViewportUnits = BrushMappingMode.Absolute, Viewport = new(0, 0, image.PixelWidth, image.PixelHeight) }, null, whole);
            else if (image is not null)
            {
                double aw = area.Right - area.Left, ah = area.Bottom - area.Top, iw = image.PixelWidth, ih = image.PixelHeight;
                var k = position switch { 0 => 1, 3 => Math.Min(aw / iw, ah / ih), _ => Math.Max(aw / iw, ah / ih) };
                double w = position == 2 ? aw : iw * k, h = position == 2 ? ah : ih * k;
                dc.DrawImage(image, new(area.Left - monitor.Left + (aw - w) / 2, area.Top - monitor.Top + (ah - h) / 2, w, h));
            }
        }
        var t = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32); t.Render(v);
        var px = new byte[width * height * 4]; t.CopyPixels(px, width * 4, 0); return new(width, height, px);
    }
}
