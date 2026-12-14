using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Deskchin.Core;
using Deskchin.Render;
using Deskchin.Shared;
namespace Deskchin.Demo;

/// <summary>A desktop that only exists in memory: plain apps with icons drawn here, a few files, and a painted wallpaper. Nobody's real desktop is in the pictures.</summary>
sealed class SampleDesktop : IDesktop, IIconChanger
{
    const int W = 1600, H = 900, Side = 48;
    // Name, two colours, and a white drawing on a 24 x 24 sheet. Lines are stroked, shapes starting with ! are filled.
    static readonly (string Name, uint Top, uint Bottom, string[] Art)[] Apps =
    [
        ("Browser", 0x5AC8FA, 0x0A6CFF, ["M12,4 A8,8 0 1 1 11.99,4 Z", "M4,12 H20", "M12,4 C7.5,9 7.5,15 12,20 C16.5,15 16.5,9 12,4"]),
        ("Messenger", 0x7BE87F, 0x1FB141, ["!M12,5 C7,5 4,8 4,11.5 C4,13.6 5.1,15.4 6.9,16.6 L6,20 L10,17.8 C10.6,17.9 11.3,18 12,18 C17,18 20,15 20,11.5 C20,8 17,5 12,5 Z"]),
        ("Calendar", 0xFF8A7A, 0xE5342B, ["M5,7 H19 V19 H5 Z", "M5,11 H19", "M9,4.5 V8", "M15,4.5 V8"]),
        ("PDF Reader", 0xFFE169, 0xF5A800, ["M6,4.5 H18 V19.5 H6 Z", "M9,9 H15", "M9,12 H15", "M9,15 H12.5"]),
        ("Calendar tasks", 0xB7A1FF, 0x6B4DE6, ["M5.5,12.5 L10,17 L18.5,7.5"]),
        ("Code", 0x6B7486, 0x2B303B, ["M9,7.5 L4.5,12 L9,16.5", "M15,7.5 L19.5,12 L15,16.5"]),
        ("Git", 0xFF9D6C, 0xE8481C, ["M8,6 V18", "M8,14 C13,14 16,12.5 16,9", "!M8,3.5 A2.3,2.3 0 1 1 7.99,3.5 Z", "!M16,5 A2.3,2.3 0 1 1 15.99,5 Z", "!M8,16 A2.3,2.3 0 1 1 7.99,16 Z"]),
        ("Terminal", 0x4ADEDE, 0x0B8F9C, ["M5.5,7.5 L10,12 L5.5,16.5", "M12,17 H18.5"]),
        ("Paint", 0xFFC46B, 0xF07A13, ["M5,19 L6.2,14.6 L15.6,5.2 L18.8,8.4 L9.4,17.8 Z", "M13.4,7.4 L16.6,10.6"]),
        ("Motion Paint", 0xC58BFF, 0x7A22E0, ["M4.5,17 C8,17 8,7 12,7 C16,7 16,17 19.5,17", "!M12,4.8 A2.2,2.2 0 1 1 11.99,4.8 Z"]),
        ("Music", 0xFF7AA8, 0xE21B5A, ["M9,17 V6.5 L18,5 V15", "!M7,14.8 A2.4,2.4 0 1 1 6.99,14.8 Z", "!M16,12.8 A2.4,2.4 0 1 1 15.99,12.8 Z"]),
        ("Photo Booth", 0x8BE0B5, 0x14906B, ["M4.5,6 H19.5 V18 H4.5 Z", "!M5.5,17 L10,11.5 L13,14.6 L15.2,12.4 L18.6,17 Z", "!M15.5,7.6 A1.5,1.5 0 1 1 15.49,7.6 Z"]),
        ("TV", 0x5E6B8C, 0x1D2540, ["M4.5,6 H19.5 V16 H4.5 Z", "M9,19 H15", "!M10.4,8.4 L14.6,11 L10.4,13.6 Z"]),
        ("Chess Game", 0xC9A27C, 0x7B4B23, ["!M9,19 H15 L14,16.5 H10 Z", "!M10.6,15.6 H13.4 L13,10.5 H11 Z", "!M12,4.5 A2.9,2.9 0 1 1 11.99,4.5 Z"]),
        ("Card Game", 0x58C77A, 0x0F7A42, ["!M12,19 C5,14 4.5,11.5 4.5,9.5 C4.5,5 10,4 12,8 C14,4 19.5,5 19.5,9.5 C19.5,11.5 19,14 12,19 Z"]),
        ("Block Game", 0x9CCB62, 0x4E7F25, ["M12,4.5 L18.8,8.3 V15.7 L12,19.5 L5.2,15.7 V8.3 Z", "M5.2,8.3 L12,12 L18.8,8.3", "M12,12 V19.5"]),
        ("Clock Manager", 0x555B68, 0x1A1C22, ["M12,4 A8,8 0 1 1 11.99,4 Z", "M12,7.5 V12 L15,14"]),
        ("VPN", 0x6FA8FF, 0x1746C9, ["M12,4 L18.5,6.5 V11.5 C18.5,15.5 15.8,18.4 12,20 C8.2,18.4 5.5,15.5 5.5,11.5 V6.5 Z", "M9,11.8 L11.2,14 L15,9.8"]),
        ("Jan", 0xA0B4FF, 0x4F4BE0, ["!M12,3.5 C12.8,9 15,11.2 20.5,12 C15,12.8 12.8,15 12,20.5 C11.2,15 9,12.8 3.5,12 C9,11.2 11.2,9 12,3.5 Z"]),
    ];
    static readonly (string Name, uint Colour)[] Files = [("گزارش ماه.pdf", 0xE5342B), ("Budget.xlsx", 0x1F9D55), ("Plan.docx", 0x2B6BE4), ("Holiday.jpg", 0x14906B), ("Poster.png", 0xC2418E), ("Song.mp3", 0xF07A13), ("Backup.zip", 0x8A6D3B)];
    static readonly string[] Folders = ["Work", "عکس‌ها"];

    readonly List<DesktopIcon> _icons = []; readonly List<Screen> _screens = []; readonly HashSet<string> _drawn = []; readonly Dictionary<(string, int), Picture> _art = []; (Picture, string)? _wall;

    public SampleDesktop()
    {
        _screens.Add(new(new(8, 8, 1584, 836, 88, 104, 20, 10), new(0, 0, W, H), new(0, 0), true));
        foreach (var a in Apps) _icons.Add(new("/d/" + a.Name, a.Name, "/d/" + a.Name, IconKind.Shortcut, 0, 0, @"C:\Apps\" + a.Name + ".exe"));
        foreach (var f in Files) _icons.Add(new("/d/" + f.Name, f.Name, "/d/" + f.Name, IconKind.File, 0, 0)); foreach (var f in Folders) _icons.Add(new("/d/" + f, f, "/d/" + f, IconKind.Folder, 0, 0));
        // A desktop the way it gets after a year: piled up on one side, strays everywhere.
        var random = new Random(11); var g = _screens[0].Grid; var taken = new HashSet<(int, int)>();
        for (var i = 0; i < _icons.Count; i++)
        {
            int c, r; do { c = (int)(Math.Pow(random.NextDouble(), 1.5) * g.Columns); r = random.Next(g.Rows); } while (!taken.Add((c, r))); var at = g.At(c, r); _icons[i] = _icons[i] with { X = at.X, Y = at.Y };
        }
    }

    public DesktopState Read() => new(_icons.ToList(), _screens.ToList(), Side, DesktopState.SnapFlag) { Scale = 1 };
    public (Picture Picture, string Stamp) Wallpaper(Screen on) => _wall ??= (Paint(W, H, d =>
    {
        d.DrawRectangle(Fade(90, 0x274BA8, 0x6E9BF2, 0xFFC59A), null, new(0, 0, W, H)); d.DrawEllipse(new SolidColorBrush(Color.FromArgb(235, 255, 226, 186)), null, new(1130, 520), 120, 120);
        Hill(0xF2A588, 0xB873A0, 590, 46, 520, .6); Hill(0x8F6BB0, 0x5A4C9C, 660, 58, 430, 2.1); Hill(0x4A4391, 0x2C2E72, 745, 50, 610, 4.0); Hill(0x232759, 0x121634, 825, 34, 380, 1.2);
        void Hill(uint top, uint foot, double y, double tall, double wide, double at)
        {
            var line = new PathGeometry([new PathFigure(new(0, H), Enumerable.Range(0, W / 8 + 2).Select(i => (PathSegment)new LineSegment(new(i * 8, y + tall * Math.Sin(i * 8 / wide * 2 * Math.PI + at) + tall * .35 * Math.Sin(i * 8 / wide * 4.6 * Math.PI + at * 2)), false)).Append(new LineSegment(new(W, H), false)), true)]);
            d.DrawGeometry(Fade(90, top, foot), null, line);
        }
    }), "sample");

    public Picture? Artwork(string path, int size)
    {
        if (_art.TryGetValue((path, size), out var done)) return done; var name = path[3..]; var app = Apps.FirstOrDefault(a => a.Name == name);
        return _art[(path, size)] = Paint(size, size, d =>
        {
            d.PushTransform(new ScaleTransform(size / 24.0, size / 24.0));
            if (app.Art is not null)
            {
                d.DrawGeometry(Fade(90, app.Top, app.Bottom), null, new RectangleGeometry(new(.8, .8, 22.4, 22.4), 5.6, 5.6)); var pen = new Pen(Brushes.White, 1.7) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round };
                d.PushTransform(new ScaleTransform(.88, .88, 12, 12)); foreach (var a in app.Art) if (a[0] == '!') d.DrawGeometry(Brushes.White, null, Geometry.Parse(a[1..])); else d.DrawGeometry(null, pen, Geometry.Parse(a));
            }
            else if (Folders.Contains(name))
            {
                d.DrawGeometry(Fade(90, 0xE9A52B, 0xD98E12), null, Geometry.Parse("M2,6 A2,2 0 0 1 4,4 H9.2 L11.4,6.4 H20 A2,2 0 0 1 22,8.4 V18 H2 Z")); d.DrawRoundedRectangle(Fade(90, 0xFFD978, 0xF6B93B), null, new(2, 8.4, 20, 12), 2, 2);
            }
            else
            {
                var colour = Files.First(f => f.Name == name).Colour; d.DrawGeometry(Brushes.White, new Pen(new SolidColorBrush(Color.FromRgb(0xC9, 0xD0, 0xDC)), .5), Geometry.Parse("M4.5,1.5 H14.5 L19.5,6.5 V22.5 H4.5 Z")); d.DrawGeometry(new SolidColorBrush(Color.FromRgb(0xD5, 0xDC, 0xE8)), null, Geometry.Parse("M14.5,1.5 L19.5,6.5 H14.5 Z"));
                d.DrawRectangle(Solid(colour), null, new(4.5, 14.5, 15, 5)); foreach (var y in new[] { 8.2, 10.8 }) d.DrawRectangle(new SolidColorBrush(Color.FromRgb(0xC3, 0xCB, 0xD8)), null, new(7, y, 10, 1.1));
            }
        });
    }

    static Color Rgb(uint c) => Color.FromRgb((byte)(c >> 16), (byte)(c >> 8), (byte)c);
    static Brush Solid(uint c) => new SolidColorBrush(Rgb(c));
    static Brush Fade(double angle, params uint[] colours) => new LinearGradientBrush(new GradientStopCollection(colours.Select((c, i) => new GradientStop(Rgb(c), (double)i / (colours.Length - 1)))), angle);
    static Picture Paint(int w, int h, Action<DrawingContext> draw)
    {
        var v = new DrawingVisual(); using (var d = v.RenderOpen()) draw(d); var r = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32); r.Render(v);
        var px = new byte[w * h * 4]; new FormatConvertedBitmap(r, PixelFormats.Bgra32, null, 0).CopyPixels(px, w * 4, 0); return new(w, h, px);
    }

    public IReadOnlyList<string> Move(IReadOnlyDictionary<string, Spot> spots, bool? snap) { for (var i = 0; i < _icons.Count; i++) if (spots.TryGetValue(_icons[i].Id, out var s)) _icons[i] = _icons[i] with { X = s.X, Y = s.Y }; return []; }
    public IReadOnlyList<string> Restore(Snapshot s) => Move(s.Spots, null);
    public IIconChanger Icons => this;
    public Task<T> Run<T>(Func<T> work) => Task.FromResult(work());

    public bool Any => _drawn.Count > 0; public bool IsChanged(string path) => _drawn.Contains(path); public bool CanChange(DesktopIcon icon) => icon.Kind == IconKind.Shortcut; public bool NeedsAdmin(DesktopIcon icon) => false; public bool ShowsElsewhere(DesktopState state) => false;
    public Picture? Original(string path) => Artwork(path, 256);
    public ChangeResult Apply(DesktopState state, Func<DesktopIcon, Picture, Func<int, Picture>> draw) { foreach (var i in state.Icons.Where(CanChange)) _drawn.Add(i.Path); return new(_drawn.Count, 0, 0); }
    ChangeResult IIconChanger.Restore() { var n = _drawn.Count; _drawn.Clear(); return new(n, 0, 0); }
}
