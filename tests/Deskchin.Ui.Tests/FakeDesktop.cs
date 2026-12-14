using Deskchin.Core;
using Deskchin.Render;
using Deskchin.Shared;
namespace Deskchin.Ui.Tests;

/// <summary>A desktop that only exists in memory, with made-up icons over a painted wallpaper.</summary>
sealed class FakeDesktop : IDesktop, IIconChanger
{
    static readonly (string Name, string Target, uint Rgb)[] Apps =
    [
        ("Safari", "/Applications/Safari.app", 0x2f8cff), ("Firefox", "/Applications/Firefox.app", 0xff7139), ("Telegram", "/Applications/Telegram.app", 0x2aabee), ("Spotify", "/Applications/Spotify.app", 0x1ed760), ("Xcode", "/Applications/Xcode.app", 0x1575f9), ("Blender", "/Applications/Blender.app", 0xea7600),
        ("Figma", "/Applications/Figma.app", 0xa259ff), ("Notes", "/System/Applications/Notes.app", 0xffcc00), ("Steam", "/Applications/Steam.app", 0x223a5e), ("VLC", "/Applications/VLC.app", 0xff8800), ("Calculator", "/System/Applications/Calculator.app", 0x505050), ("Chess", "/System/Applications/Chess.app", 0x8b5a2b),
    ];
    static readonly string[] Files = ["گزارش ماه.pdf", "budget.xlsx", "holiday.jpg", "poster.png", "song.mp3", "backup.zip", "plan.docx", "notes.txt"];

    public List<DesktopIcon> Items { get; } = []; public List<Screen> Screens { get; } = [];
    public uint Flags { get; set; } public bool FixedGrid { get; set; } public Trouble? Broken { get; set; } public int Moves { get; private set; }
    readonly HashSet<string> _drawn = [];

    public FakeDesktop(int screens = 1)
    {
        for (var n = 0; n < screens; n++) Screens.Add(new(new(n * 1920 + 4, 31, 1904, 970, 136, 138, 36, 8), new(n * 1920, 0, 1920, 1080), new(n * 1920, 0), n == 0));
        foreach (var (name, target, _) in Apps) Items.Add(new("/d/" + name, name, "/d/" + name, IconKind.Shortcut, 0, 0, target)); foreach (var f in Files) Items.Add(new("/d/" + f, f, "/d/" + f, IconKind.File, 0, 0)); Items.Add(new("/d/Work", "Work", "/d/Work", IconKind.Folder, 0, 0)); Items.Add(new("/d/عکس‌ها", "عکس‌ها", "/d/عکس‌ها", IconKind.Folder, 0, 0));
        var random = new Random(4); for (var i = 0; i < Items.Count; i++) { var s = Screens[i % Screens.Count]; var at = s.Grid.At((i * 5 + random.Next(3)) % s.Grid.Columns, (i * 3 + i / 7) % s.Grid.Rows); Items[i] = Items[i] with { X = at.X, Y = at.Y }; }
    }

    public DesktopState Read() => Broken is { } b ? throw new DesktopException(b) : new(Items.ToList(), Screens.ToList(), 64, Flags) { FixedGrid = FixedGrid, Scale = 2 };
    public (Picture Picture, string Stamp) Wallpaper(Screen on)
    {
        int w = on.Bounds.Width, h = on.Bounds.Height; var px = new byte[w * h * 4];
        for (var y = 0; y < h; y++) for (var x = 0; x < w; x++)
        {
            double u = (double)x / w, v = (double)y / h, wave = .5 + .5 * Math.Sin(u * 5 + v * 4 + Math.Sin(v * 6) * .8); var at = (y * w + x) * 4;
            px[at] = (byte)(150 + 90 * wave); px[at + 1] = (byte)(90 + 110 * v * wave + 30 * u); px[at + 2] = (byte)(40 + 170 * u * (1 - wave) + 40 * v); px[at + 3] = 255;
        }
        return (new(w, h, px), "painted" + w);
    }
    public Picture? Artwork(string path, int size)
    {
        var rgb = Apps.FirstOrDefault(a => "/d/" + a.Name == path).Rgb; if (rgb == 0) rgb = path.Contains('.') ? 0xf4f6fbu : 0x5fb2f2u; var px = new byte[size * size * 4];
        for (var y = 0; y < size; y++) for (var x = 0; x < size; x++)
        {
            double u = 2.0 * x / size - 1, v = 2.0 * y / size - 1; if (Math.Pow(Math.Abs(u / .9), 5) + Math.Pow(Math.Abs(v / .9), 5) > 1) continue; var mark = u * u + v * v < .16; var at = (y * size + x) * 4;
            for (var c = 0; c < 3; c++) px[at + c] = mark ? (byte)(rgb == 0xf4f6fb ? 120 : 255) : (byte)(rgb >> 8 * c); px[at + 3] = 255;
        }
        return new(size, size, px);
    }
    public IReadOnlyList<string> Move(IReadOnlyDictionary<string, Spot> spots, bool? snap) { Moves++; for (var i = 0; i < Items.Count; i++) if (spots.TryGetValue(Items[i].Id, out var s)) Items[i] = Items[i] with { X = s.X, Y = s.Y }; Flags &= ~DesktopState.AutoArrangeFlag; return []; }
    public IReadOnlyList<string> Restore(Snapshot s) { var lost = Move(s.Spots, null); Flags = s.ViewFlags; return lost; }
    public IIconChanger Icons => this;
    public Task<T> Run<T>(Func<T> work) => Task.Run(work);

    public bool Any => _drawn.Count > 0; public bool IsChanged(string path) => _drawn.Contains(path); public bool CanChange(DesktopIcon icon) => icon.Kind == IconKind.Shortcut; public bool NeedsAdmin(DesktopIcon icon) => false; public bool ShowsElsewhere(DesktopState state) => false;
    public Picture? Original(string path) => Artwork(path, 256);
    public ChangeResult Apply(DesktopState state, Func<DesktopIcon, Picture, Func<int, Picture>> draw) { foreach (var i in state.Icons.Where(CanChange)) { draw(i, Original(i.Path)!)(128); _drawn.Add(i.Path); } return new(_drawn.Count, 0, state.Icons.Count - _drawn.Count); }
    ChangeResult IIconChanger.Restore() { var n = _drawn.Count; _drawn.Clear(); return new(n, 0, 0); }
}
