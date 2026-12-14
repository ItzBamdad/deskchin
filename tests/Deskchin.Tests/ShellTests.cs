using System.IO;
using System.Text.Json;
using System.Windows.Media.Imaging;
using Deskchin.Core;
using Deskchin.Render;
using Deskchin.Shared;
using Deskchin.Shell;
namespace Deskchin.Tests;

/// <summary>Works on throwaway shortcuts and a throwaway registry key. The real desktop is only ever read.</summary>
public sealed class ShellTests : IDisposable
{
    readonly string _dir = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "deskchin-shell-" + Guid.NewGuid().ToString("N"))).FullName;
    static readonly string Notepad = Path.Combine(Environment.SystemDirectory, "notepad.exe");
    const string TestKey = @"Software\DeskchinTests\";
    public void Dispose() { Directory.Delete(_dir, true); Microsoft.Win32.Registry.CurrentUser.DeleteSubKeyTree(TestKey.TrimEnd('\\'), false); }

    static void Sta(Action act) { Exception? error = null; var t = new Thread(() => { try { act(); } catch (Exception e) { error = e; } }); t.SetApartmentState(ApartmentState.STA); t.Start(); t.Join(); if (error is not null) throw new Xunit.Sdk.XunitException(error.ToString()); }
    static Picture Red(int n) { var px = new byte[n * n * 4]; for (var i = 0; i < px.Length; i += 4) { px[i + 2] = 255; px[i + 3] = 255; } return new(n, n, px); }
    static Func<int, Picture> RedIcon(DesktopIcon _, Picture __) => Red;
    static readonly IconSizes Usual = IconSizes.For(48, 1);
    static bool IsRed(Picture p) { var i = (p.Height / 2 * p.Width + p.Width / 2) * 4; return p.Bgra[i + 2] > 240 && p.Bgra[i] < 15 && p.Bgra[i + 1] < 15; }
    DesktopIcon Link(string name) { var p = Path.Combine(_dir, name); Shortcut.Create(p, Notepad); return new(p, name, p, IconKind.Shortcut, 0, 0, Notepad); }
    DesktopIcon Url(string name, string extra) { var p = Path.Combine(_dir, name); File.WriteAllText(p, "[InternetShortcut]\r\nURL=steam://rungameid/1\r\n" + extra); return new(p, name, p, IconKind.Shortcut, 0, 0, "steam://rungameid/1"); }
    IconChanger Changer() => new(Path.Combine(_dir, "data"), Path.Combine(_dir, "shared"));
    static bool Never(string _) => throw new InvalidOperationException("must not ask for admin");

    [Fact] public void Shortcut_icons_change_and_come_back() => Sta(() =>
    {
        var plain = Link("نوت‌پد تست.lnk"); var custom = Link("custom.lnk"); Shortcut.SetIcon(custom.Path, @"C:\Windows\System32\shell32.dll,-16"); var url = Url("game.url", "IconFile=C:\\x\\g.ico\r\nIconIndex=3\r\n"); var bare = Url("bare.url", "");
        DesktopIcon[] all = [plain, custom, url, bare]; var before = all.Select(i => Shortcut.Icon(i.Path)).ToList(); var art = DesktopView.Artwork(plain.Path)!; var small = DesktopView.Artwork(plain.Path, 32)!;
        Assert.Equal(["", @"C:\Windows\System32\shell32.dll,-16", @"C:\x\g.ico,3", ""], before);

        var r = Changer().Apply(all, Usual, RedIcon, Never); Assert.Equal(new ChangeResult(4, 0, 0), r);
        Assert.True(IsRed(DesktopView.Artwork(plain.Path, 48)!));
        foreach (var n in new[] { 16, 32, 256 }) Assert.False(IsRed(DesktopView.Artwork(plain.Path, n)!), $"{n} px leaks to the taskbar or Start"); Assert.All(small.Bgra.Zip(DesktopView.Artwork(plain.Path, 32)!.Bgra), p => Assert.InRange(p.First - p.Second, -2, 2));
        Assert.Equal(Notepad, Shortcut.Target(plain.Path), ignoreCase: true); Assert.Equal("steam://rungameid/1", Shortcut.Target(url.Path));
        Assert.Equal(art.Bgra, Changer().Original(plain.Path)!.Bgra);                                    // the artwork survives, so a redraw starts from the real icon

        Assert.Equal(4, Changer().Apply(all, Usual, RedIcon, Never).Done); Assert.Equal(4, Directory.GetFiles(Path.Combine(_dir, "data", "icons"), "*.ico").Length);   // a second run leaves no litter
        var again = Changer(); Assert.Equal(new ChangeResult(4, 0, 0), again.Restore(Never)); Assert.False(again.Any);
        Assert.Equal(before, all.Select(i => Shortcut.Icon(i.Path))); Assert.Equal(art.Bgra, DesktopView.Artwork(plain.Path)!.Bgra); Assert.Empty(Directory.GetFiles(Path.Combine(_dir, "data", "icons")));
    });

    [Theory, InlineData(48, 1.0, 48, 32), InlineData(96, 1.0, 256, 48), InlineData(72, 1.5, 72, 48), InlineData(60, 1.25, 60, 40), InlineData(32, 1.0, 32, 16), InlineData(256, 1.0, 256, 48)]
    public void Only_the_desktops_own_size_is_redrawn(int desktop, double scale, int redrawn, int original)
    {
        var s = IconSizes.For(desktop, scale); Assert.Contains(redrawn, s.Redrawn); Assert.Contains(desktop, s.Redrawn); Assert.Contains(original, s.Original); Assert.Empty(s.Redrawn.Intersect(s.Original));
        Assert.Equal(desktop > 32 * scale, s.Original.Contains((int)(32 * scale)));                         // the taskbar's size
    }

    [Theory, InlineData(60, 1.0), InlineData(72, 1.25), InlineData(84, 1.5), InlineData(40, 1.25), InlineData(56, 1.75)]
    public void A_scaling_Windows_has_no_exact_size_for_gets_the_big_picture_too(int desktop, double explorer) => Assert.Contains(256, IconSizes.For(desktop, explorer).Redrawn);      // seen on Windows 10 and 11

    [Fact] public void A_web_shortcut_shows_its_new_icon_at_once_and_comes_back_whole() => Sta(() =>
    {
        var web = Url("site.url", "Modified=70B2\r\n[Extra]\r\nKept=1\r\n"); var whole = File.ReadAllText(web.Path); var before = DesktopView.Artwork(web.Path, 48)!; var c = Changer();
        c.Apply([web], Usual, RedIcon, Never); var now = DesktopView.Artwork(web.Path, 48)!; var mid = (24 * 48 + 24) * 4; Assert.Equal((0, 0, 255), (now.Bgra[mid], now.Bgra[mid + 1], now.Bgra[mid + 2]));
        foreach (var n in new[] { 16, 32, 48, 256 }) Assert.True(IsRed(DesktopView.Extract(Shortcut.Icon(web.Path), n)!));                      // Windows often takes a smaller one for these
        c.Restore(Never); Assert.Equal(before.Bgra, DesktopView.Artwork(web.Path, 48)!.Bgra); Assert.Equal(whole, File.ReadAllText(web.Path));
    });

    [Fact] public void An_icon_someone_else_changed_later_is_left_to_them() => Sta(() =>
    {
        var i = Link("a.lnk"); Changer().Apply([i], Usual, RedIcon, Never); Shortcut.SetIcon(i.Path, @"C:\Windows\System32\shell32.dll,-16");
        var c = Changer(); Assert.False(IsRed(c.Original(i.Path)!)); c.Restore(Never); Assert.Equal(@"C:\Windows\System32\shell32.dll,-16", Shortcut.Icon(i.Path)); Assert.False(c.Any);
    });

    [Fact] public void Files_and_folders_are_skipped() => Sta(() =>
    {
        var f = Path.Combine(_dir, "note.txt"); File.WriteAllText(f, "hi");
        Assert.Equal(new ChangeResult(0, 0, 2), Changer().Apply([new(f, "note", f, IconKind.File, 0, 0), new(_dir, "d", _dir, IconKind.Folder, 0, 0)], Usual, RedIcon, Never)); Assert.Equal("hi", File.ReadAllText(f));
    });

    [Fact] public void Admin_helper_touches_only_shortcuts_directly_on_the_desktop_it_is_given() => Sta(() =>
    {
        var ok = Link("ok.lnk"); var sub = Directory.CreateDirectory(Path.Combine(_dir, "sub")).FullName; var inSub = Path.Combine(sub, "in.lnk"); Shortcut.Create(inSub, Notepad); var txt = Path.Combine(_dir, "x.txt"); File.WriteAllText(txt, "same");
        var job = Path.Combine(sub, "job.json"); IconChanger.Job[] jobs = [new(ok.Path, "C:\\new.ico,0"), new(inSub, "C:\\new.ico,0"), new(_dir + @"\sub\..\sub\in.lnk", "C:\\new.ico,0"), new(txt, "C:\\new.ico,0")]; File.WriteAllText(job, JsonSerializer.Serialize(jobs));
        Assert.Equal(1, IconChanger.RunJob(job, _dir)); Assert.Equal(@"C:\new.ico,0", Shortcut.Icon(ok.Path)); Assert.Equal("", Shortcut.Icon(inSub)); Assert.Equal("same", File.ReadAllText(txt));
    });

    [Fact] public void Recycle_bin_changes_both_states_and_comes_back_exactly() => Sta(() =>
    {
        var saved = SystemIcon.Root; SystemIcon.Root = TestKey;
        try
        {
            const string id = "{645FF040-5081-101B-9F08-00AA002F954E}"; string K(string n) => TestKey + id + @"\DefaultIcon|" + n; const string empty = @"%SystemRoot%\System32\imageres.dll,-55", full = @"%SystemRoot%\System32\imageres.dll,-54";
            SystemIcon.Set(K("empty"), empty); SystemIcon.Set(K("full"), full); SystemIcon.Set(K(""), full); var bin = new DesktopIcon("::" + id, "bin", "::" + id, IconKind.System, 0, 0); var drawn = new List<int>();
            Func<int, Picture> Draw(DesktopIcon i, Picture p) { drawn.Add(p.Bgra.Sum(b => b)); return RedIcon(i, p); }
            Assert.Equal(1, Changer().Apply([bin], Usual, Draw, Never).Done); var now = SystemIcon.Read(id); Assert.Equal(now[K("full")], now[K("")]); Assert.NotEqual(now[K("empty")], now[K("full")]); Assert.Equal(2, drawn.Distinct().Count());
            SystemIcon.Set(K(""), now[K("empty")]);                                                      // Windows does this when the bin is emptied
            Changer().Apply([bin], Usual, Draw, Never); now = SystemIcon.Read(id); Assert.Equal(now[K("empty")], now[K("")]);
            Changer().Restore(Never); now = SystemIcon.Read(id); Assert.Equal((empty, full), (now[K("empty")], now[K("full")])); Assert.Equal(empty, now[K("")]);
        }
        finally { SystemIcon.Root = saved; }
    });

    static MonitorInfo Display(int x, int y, int w, int h, bool main = false, int taskbar = 48) => new() { Monitor = new() { Left = x, Top = y, Right = x + w, Bottom = y + h }, Work = new() { Left = x, Top = y, Right = x + w, Bottom = y + h - taskbar }, Flags = main ? 1 : 0 };
    static DesktopIcon At(int x, int y) => new($"{x},{y}", "i", "i", IconKind.File, x, y);

    [Fact] public void A_monitor_left_of_the_main_one_shifts_the_icons_coordinates()
    {
        // The main display is at 0,0 and a taller one stands to its left, 200 px higher. The desktop window starts at that one's corner.
        var (s, size) = DesktopView.Measure([Display(0, 0, 1920, 1080, true), Display(-1200, -200, 1200, 1920)], new Point { X = -1200, Y = -200 }, [At(1214, 202), At(1214, 302), At(1290, 202)], 76, 100, 48, 96);
        Assert.Equal([false, true], s.Select(x => x.Main)); Assert.Equal(new Area(0, 0, 1200, 1920), s[0].Bounds); Assert.Equal(new Area(1200, 200, 1920, 1080), s[1].Bounds); Assert.Equal(new Spot(-1200, -200), s[0].Corner);
        Assert.Equal(new Spot(1214, 202), s[1].Grid.At(0, 0)); Assert.Equal(new Spot(14, 2), s[0].Grid.At(0, 0)); Assert.Equal((10, 18, 48), (s[1].Grid.Rows, s[0].Grid.Rows, size));
        var state = new DesktopState([], s, size, 0); Assert.Equal((0, 1, 1), (state.ScreenOf(10, 10), state.ScreenOf(1300, 900), state.ScreenOf(-9000, 5)));
    }

    [Fact] public void Display_scaling_gives_the_real_icon_size()
    {
        var (s, size) = DesktopView.Measure([Display(0, 0, 2560, 1440, true)], new Point(), [At(21, 3), At(21, 153), At(135, 3)], 114, 150, 48, 144); Assert.Equal(72, size); Assert.Equal((21, 3), (s[0].Grid.OffsetX, s[0].Grid.OffsetY));
    }

    [Theory, InlineData(0, 50, 50), InlineData(2, 5, 5), InlineData(3, 50, 5), InlineData(4, 5, 5), InlineData(1, 5, 5)]
    public void Wallpaper_is_laid_out_like_windows_does(int position, int x, int y) => Sta(() =>
    {
        var red = BitmapSource.Create(40, 40, 96, 96, System.Windows.Media.PixelFormats.Bgra32, null, Red(40).Bgra, 160); red.Freeze(); var m = new Rect { Right = 200, Bottom = 100 };
        var p = Wallpaper.Compose(red, position, 0x00FF00, 200, 100, m, m); bool Is(int px, int py) => p.Bgra[(py * 200 + px) * 4 + 2] > 200;
        Assert.True(position is 0 or 3 ? Is(100, 50) : Is(x, y)); if (position is 0 or 3) Assert.False(Is(5, 5));          // centre and fit leave the background colour at the sides
    });

    [Fact, Trait("Needs", "Desktop")] public void Reads_the_real_desktop_without_changing_it() => Sta(() =>
    {
        var a = DesktopView.Read(); var main = a.Screens[a.MainScreen]; Assert.InRange(main.Grid.CellWidth, 40, 400); Assert.InRange(a.IconSize, 16, 256); Assert.True(main.Bounds.Width > 600);
        foreach (var s in a.Screens) { var (wall, stamp) = Wallpaper.Read(s); Assert.Equal((s.Bounds.Width, s.Bounds.Height), (wall.Width, wall.Height)); Assert.NotEmpty(stamp); }
        foreach (var i in a.Icons) Assert.NotNull(DesktopView.Artwork(i.Path));
        if (Environment.GetEnvironmentVariable("DESKCHIN_TRY_MOVE") is not null) Assert.Empty(DesktopView.Move(a.Icons.ToDictionary(i => i.Id, i => new Spot(i.X, i.Y)), null));     // sends every icon to where it already is
        var b = DesktopView.Read(); Assert.Equal(a.Icons, b.Icons); Assert.Equal(a.Flags, b.Flags);
        if (Environment.GetEnvironmentVariable("DESKCHIN_SHOW") is { } f) File.WriteAllLines(f, a.Icons.Select(i => $"{i.X,5},{i.Y,4}  {i.Kind,-8} {i.Category,-11} {i.Name}").Prepend($"{string.Join(" ", a.Screens)} icon={a.IconSize} flags={a.Flags:X}"));
    });
}
