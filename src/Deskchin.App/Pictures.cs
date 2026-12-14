using System.Runtime.CompilerServices;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Deskchin.Render;
namespace Deskchin.App;

/// <summary>Turns Deskchin's own pictures into ones WPF can draw, once each.</summary>
static class Pictures
{
    static readonly ConditionalWeakTable<Picture, BitmapSource> Made = [];
    public static ImageSource? Shown(this Picture? p) => p is null ? null : Made.GetValue(p, p => { var b = BitmapSource.Create(p.Width, p.Height, 96, 96, PixelFormats.Bgra32, null, p.Bgra, p.Width * 4); b.Freeze(); return b; });
}
