using Deskchin.Core;
using Deskchin.Platforms.Mac;
using Deskchin.Render;
using Deskchin.Shared;
namespace Deskchin.Platforms.Tests;

public class SharedTests
{
    [Fact] public void Reads_what_finder_answers()
    {
        const char F = '\u001f', R = '\u001e'; var (look, items) = MacDesktop.Parse($"snap to grid{F}64{F}12{R}notes.txt{F}notes{F}document file{F}100{F}958{F}file:///Users/me/Desktop/notes.txt{R}گزارش{F}گزارش{F}folder{F}-1{F}-1{F}file:///Users/me/Desktop/%DA%AF%D8%B2%D8%A7%D8%B1%D8%B4/{R}\n");
        Assert.Equal("snap to grid", look[0]); Assert.Equal(2, items.Count); Assert.Equal((100, 958), (items[0].X, items[0].Y)); if (!OperatingSystem.IsWindows()) Assert.Equal("/Users/me/Desktop/گزارش", items[1].Path);
    }

    [Fact] public void The_mac_grid_is_as_roomy_as_finders_own()
    {
        // A 1024 x 768 Mac with the Dock at the bottom. Finder itself puts the first icon's centre at 958, 71 and the next ones 112 lower and 124 to the left.
        var g = MacDesktop.Measure(new(0, 0, 1024, 768, 0, 31, 1024, 674, 1, null, 3, true, [0, 0, 0]), true, 64, 12, 54).Grid; var first = g.At(g.Columns - 1, 0);
        Assert.Equal((8, 6), (g.Columns, g.Rows)); Assert.InRange(first.X + 32, 950, 966); Assert.Equal(71, first.Y + 32); Assert.InRange(g.CellWidth, 124, 132); Assert.InRange(g.CellHeight, 112, 118);
    }

    [Fact] public void Names_cannot_break_out_of_the_finder_script()
    {
        var s = MacDesktop.MoveScript([(new("a\" to {0, 0} \\", "", "document file", 0, 0, ""), new(5, 6))]); Assert.Contains("item \"a\\\" to {0, 0} \\\\\" of desktop to {5, 6}", s);
    }

    static readonly Screen Wide = new(new(0, 0, 1904, 1026, 112, 114, 24, 8), new(0, 0, 1920, 1080), new(0, 0), true);
    static List<DesktopIcon> Icons(int n) => Enumerable.Range(0, n).Select(i => new DesktopIcon("/d/" + i, "icon " + i, "/d/" + i, IconKind.File, 0, 0) { Category = (Category)(i % 12) }).ToList();

    [Fact] public void Shapes_stay_on_a_fixed_grid_with_one_icon_in_each_cell()
    {
        foreach (var n in new[] { 1, 7, 24, 60, 140 })
            foreach (var kind in Layouts.For(1))
            {
                var spots = Layouts.Arrange(kind, Icons(n), [Wide.Grid], 0, true); Assert.Equal(n, spots.Count); Assert.Equal(n, spots.Values.Distinct().Count()); Assert.All(spots.Values, s => Assert.Equal(s, Wide.Grid.Snap(s)));
                var seats = Cells.Settle(spots, [Wide], _ => 0); Assert.All(spots, p => Assert.Equal(p.Value, Wide.Grid.At(seats[p.Key].Column, seats[p.Key].Row)));
            }
    }

    [Fact] public void Two_icons_never_share_a_cell()
    {
        var seats = Cells.Settle(Enumerable.Range(0, 30).Select(i => KeyValuePair.Create("i" + i, new Spot(30, 10))), [Wide], _ => 0); Assert.Equal(30, seats.Values.Distinct().Count()); Assert.Equal(new(0, 0, 0), seats["i0"]);
        var filled = new Dictionary<string, Seat> { ["a"] = new(0, 16, 0) }; Cells.Fill(filled, ["b", "c"], 0, Wide.Grid, false, true); Assert.Equal(new Seat(0, 16, 1), filled["b"]); Assert.Equal(new Seat(0, 16, 2), filled["c"]);
    }

    [Theory]
    [InlineData("Safari", "/Applications/Safari.app", Category.Browser)] [InlineData("Notes", "/System/Applications/Notes.app", Category.Office)] [InlineData("My notes", "/Users/me/Documents/My notes.txt", Category.Documents)]
    [InlineData("Xcode", "/Applications/Xcode.app", Category.Development)] [InlineData("Final Cut Pro", "/Applications/Final Cut Pro.app", Category.Creative)] [InlineData("Chess", "/System/Applications/Chess.app", Category.Games)] [InlineData("example", "https://example.com/", Category.Browser)]
    public void Recognises_mac_apps(string name, string target, Category expected) => Assert.Equal(expected, Classifier.Classify(new("x", name, "/Users/me/Desktop/" + name, IconKind.Shortcut, 0, 0, target)));

    [Theory]
    [InlineData("Files", "nautilus", Category.Tools)] [InlineData("Dolphin", "dolphin", Category.Tools)] [InlineData("Dateien", "/usr/bin/nautilus", Category.Tools)] [InlineData("Konsole", "konsole", Category.Development)] [InlineData("Portal 2", "steam://rungameid/620", Category.Games)]
    [InlineData("Zorp", "/opt/zorp/zorp-1.2", Category.Other)] [InlineData("Docs", "file:///home/me/report.pdf", Category.Documents)]
    public void Recognises_linux_apps(string name, string target, Category expected) => Assert.Equal(expected, Classifier.Classify(new("x", name, "/home/me/Desktop/x.desktop", IconKind.Shortcut, 0, 0, target)));

    [Fact] public void Pictures_survive_saving_and_svg_is_drawn()
    {
        var folder = Directory.CreateTempSubdirectory().FullName;
        var px = new byte[4 * 4 * 4]; for (var i = 0; i < px.Length; i += 4) { px[i] = 10; px[i + 1] = 200; px[i + 2] = 90; px[i + 3] = (byte)(i < 32 ? 255 : 0); }
        Images.SavePng(new(4, 4, px), Path.Combine(folder, "a.png")); var back = Images.Load(Path.Combine(folder, "a.png"))!; Assert.Equal((4, 4), (back.Width, back.Height)); Assert.Equal(px[..32], back.Bgra[..32]); Assert.Equal(0, back.Bgra[63]);
        File.WriteAllText(Path.Combine(folder, "a.svg"), "<svg xmlns='http://www.w3.org/2000/svg' width='16' height='16'><rect width='8' height='16' fill='#ff0000'/></svg>"); var svg = Images.Square(Path.Combine(folder, "a.svg"), 64)!;
        Assert.Equal([0, 0, 255, 255], svg.Bgra.Skip((32 * 64 + 10) * 4).Take(4)); Assert.Equal(0, svg.Bgra[(32 * 64 + 50) * 4 + 3]);
        var wall = Images.Wallpaper(Path.Combine(folder, "a.png"), Fit.Centre, 0x336699, 100, 60); Assert.Equal([0x99, 0x66, 0x33, 255], wall.Bgra[..4]); Assert.Null(Images.Square(Path.Combine(folder, "no.png"), 10)); Directory.Delete(folder, true);
    }

    /// <summary>An icon store that only remembers which picture each file has.</summary>
    sealed class Slot : IIconSlot
    {
        public Dictionary<string, string> Icon { get; } = []; public int Batches;
        public bool CanChange(DesktopIcon icon) => icon.Kind == IconKind.Shortcut; public string Read(string path, bool keep) => Icon.GetValueOrDefault(path, ""); public string Set(string path, string png) { if (path.EndsWith("bad")) throw new IOException(); return Icon[path] = png; }
        public void Write(string path, string was) => Icon[path] = was; public Picture? Artwork(string path, int size) => new(size, size, new byte[size * size * 4]); public void Done() => Batches++;
    }

    [Fact] public void Icons_change_and_come_back()
    {
        var folder = Directory.CreateTempSubdirectory().FullName; var a = Path.Combine(folder, "a"); var bad = Path.Combine(folder, "bad"); File.WriteAllText(a, ""); File.WriteAllText(bad, ""); var slot = new Slot { Icon = { [a] = "firefox" } }; var changer = new FileIconChanger(folder, slot);
        var state = new DesktopState([new(a, "a", a, IconKind.Shortcut, 0, 0), new(bad, "bad", bad, IconKind.Shortcut, 0, 0), new("f", "f", "f", IconKind.File, 0, 0)], [Wide], 64, 0);
        Func<DesktopIcon, Picture, Func<int, Picture>> draw = (_, _) => n => new(n, n, Enumerable.Repeat((byte)255, n * n * 4).ToArray());
        Assert.Equal(new(1, 0, 2), changer.Apply(state, draw)); Assert.True(File.Exists(slot.Icon[a])); Assert.False(changer.IsChanged(bad)); Assert.Equal(0, changer.Original(a)!.Bgra[0]);
        var first = slot.Icon[a]; changer = new(folder, slot); changer.Apply(state, draw); Assert.NotEqual(first, slot.Icon[a]); Assert.False(File.Exists(first));                         // a second run, after a restart, still knows the original
        Assert.Equal(new(1, 0, 0), changer.Restore()); Assert.Equal("firefox", slot.Icon[a]); Assert.False(changer.Any); Assert.Empty(Directory.GetFiles(Path.Combine(folder, "icons")));

        changer.Apply(state, draw); slot.Icon[a] = "chosen by the user"; changer.Restore(); Assert.Equal("chosen by the user", slot.Icon[a]); Directory.Delete(folder, true);
    }

    [Fact] public void Every_system_has_its_own_words()
    {
        foreach (var fa in new[] { false, true }) foreach (var os in new[] { Os.Mac, Os.Gnome, Os.Kde })
        {
            Text.Fa = fa; Text.On = os; var all = string.Join(" ", Enum.GetValues<Trouble>().Select(Text.NoDesktop).Append(Text.AutoArrangeNote).Append(Text.SnapNote(true)).Append(Text.SnapNote(os != Os.Mac)).Append(Text.Done(3, 1)).Append(Text.Failed("x")).Append(Text.Layout(LayoutKind.Dock, 1).Note).Append(Text.LookNote(5, 2, 0, false)).Append(Text.Found(4)));
            Assert.DoesNotContain("Windows", all); Assert.DoesNotContain("ویندوز", all); Assert.DoesNotContain("taskbar", all); Assert.DoesNotContain("تسک‌بار", all);
        }
        Text.Fa = false; Text.On = Os.Windows;
    }

    [Fact] public void Finds_the_icon_a_mac_file_carries()
    {
        byte[] icon = [.. "icns"u8, 0, 0, 0, 12, 1, 2, 3, 4], start = [0, 0, 1, 0, .. "icns"u8, 0x7f, 0, 0, 0];                         // the name also stands alone in the list at the end of a fork
        Assert.Equal(icon, Deskchin.Platforms.Mac.MacDesktop.Icns([.. start, .. icon, 9, 9, .. "icns"u8])); Assert.Null(Deskchin.Platforms.Mac.MacDesktop.Icns(start)); Assert.Null(Deskchin.Platforms.Mac.MacDesktop.Icns(null));
    }
}
