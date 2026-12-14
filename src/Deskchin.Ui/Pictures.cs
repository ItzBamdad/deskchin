using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Deskchin.Render;
namespace Deskchin.Ui;

/// <summary>Turns Deskchin's own pictures into ones Avalonia can draw, once each.</summary>
static class Pictures
{
    static readonly ConditionalWeakTable<Picture, Bitmap> Made = [];
    public static Bitmap? Shown(this Picture? p) => p is null ? null : Made.GetValue(p, p =>
    {
        var pin = GCHandle.Alloc(p.Bgra, GCHandleType.Pinned); try { return new(PixelFormats.Bgra8888, AlphaFormat.Unpremul, pin.AddrOfPinnedObject(), new PixelSize(p.Width, p.Height), new Vector(96, 96), p.Width * 4); } finally { pin.Free(); }
    });
}
