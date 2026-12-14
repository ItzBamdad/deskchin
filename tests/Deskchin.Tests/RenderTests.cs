using System.Buffers.Binary;
using Deskchin.Render;
namespace Deskchin.Tests;

public class RenderTests
{
    static Picture Draw(int n, Func<int, int, (int R, int G, int B, int A)> at)
    {
        var px = new byte[n * n * 4];
        for (var y = 0; y < n; y++) for (var x = 0; x < n; x++) { var (r, g, b, a) = at(x, y); var i = (y * n + x) * 4; px[i] = (byte)b; px[i + 1] = (byte)g; px[i + 2] = (byte)r; px[i + 3] = (byte)a; }
        return new(n, n, px);
    }
    static bool In(int x, int y, int cx, int cy, int r) => (x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r;
    static readonly Picture Wall = Draw(400, (x, y) => (x * 255 / 400, 90, 200, 255));
    // a white disc on a blue gradient plate
    static readonly Picture Plated = Draw(256, (x, y) => In(x, y, 128, 128, 60) ? (255, 255, 255, 255) : (20, 60 + y / 4, 200, 255));

    [Fact] public void Symbol_is_lifted_off_its_plate()
    {
        var s = Symbol.From(Plated); Assert.Equal(SymbolKind.Plate, s.Kind);
        Assert.True(s.Mask[128 * 256 + 128] > .95f); Assert.True(s.Mask[30 * 256 + 30] < .05f); Assert.InRange(s.Bounds.R - s.Bounds.L, 115, 126);
    }
    [Fact] public void One_colour_icon_keeps_its_outline() => Assert.Equal(SymbolKind.Flat, Symbol.From(Draw(256, (x, y) => In(x, y, 128, 128, 90) && !In(x, y, 128, 128, 50) ? (200, 30, 30, 255) : (0, 0, 0, 0))).Kind);
    [Fact] public void Detailed_icon_keeps_its_tones() => Assert.Equal(SymbolKind.Tone, Symbol.From(Draw(256, (x, y) => In(x, y, 128, 128, 120) ? (x, x, x, 255) : (0, 0, 0, 0))).Kind);
    [Fact] public void Empty_and_tiny_icons_do_not_crash() { Symbol.From(Draw(256, (_, _) => (0, 0, 0, 0))); Symbol.From(Draw(1, (_, _) => (9, 9, 9, 255))); Symbol.From(Draw(16, (x, y) => (x * 9, y * 9, 0, 255))); }

    [Theory, InlineData(16), InlineData(48), InlineData(72), InlineData(256)]
    public void Tile_is_solid_inside_and_clear_in_the_corners(int n)
    {
        var t = Glass.Tile(Symbol.From(Plated), n, IconLook.Glass, new Backdrop(Wall, 48), 100, 100, 48);
        Assert.Equal((n, n), (t.Width, t.Height)); Assert.Equal(255, t.Bgra[(n / 2 * n + n / 2) * 4 + 3]); Assert.True(t.Bgra[3] < 20);
    }

    [Fact] public void Graphite_is_much_darker_than_glass_and_both_show_the_wallpaper()
    {
        var s = Symbol.From(Plated); var back = new Backdrop(Wall, 48);
        double Mean(IconLook l, double x) { var t = Glass.Tile(s, 96, l, back, x, 100, 48); double sum = 0; for (var y = 12; y < 20; y++) for (var c = 0; c < 3; c++) sum += t.Bgra[(y * 96 + 48) * 4 + c]; return sum / 24; }
        Assert.True(Mean(IconLook.Glass, 100) > Mean(IconLook.Graphite, 100) + 60);
        Assert.True(Mean(IconLook.Glass, 330) > Mean(IconLook.Glass, 20) + 10);       // redder on the right, so a moved icon looks different
    }

    [Fact] public void Premultiplied_icons_get_their_colour_back()
    {
        Assert.Equal([200, 100, 50, 128], Picture.FromShell(1, 1, [100, 50, 25, 128]).Bgra.Select(b => b is 199 or 201 ? 200 : b is 99 or 101 ? 100 : b is 49 or 51 ? 50 : (int)b));
        Assert.Equal(255, Picture.FromShell(1, 1, [10, 20, 30, 0]).Bgra[3]);
    }

    [Fact] public void Ico_lists_every_size_and_its_data_fits()
    {
        var sizes = new[] { 16, 32, 48, 256 }; var ico = IcoFile.Write(sizes.Select(n => Draw(n, (_, _) => (1, 2, 3, 255)))); Assert.Equal(4, BitConverter.ToInt16(ico, 4));
        for (var i = 0; i < 4; i++)
        {
            var e = 6 + i * 16; Assert.Equal(sizes[i] % 256, ico[e]); int length = BitConverter.ToInt32(ico, e + 8), at = BitConverter.ToInt32(ico, e + 12); Assert.True(at + length <= ico.Length);
            if (sizes[i] == 256) { Assert.Equal(0x89, ico[at]); Assert.Equal(256, BinaryPrimitives.ReadInt32BigEndian(ico.AsSpan(at + 16))); } else Assert.Equal(40, BitConverter.ToInt32(ico, at));
        }
    }
}
