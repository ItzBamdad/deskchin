using System.IO;
using Deskchin.Core;
namespace Deskchin.Tests;

/// <summary>Layouts over several monitors, the user's own layouts, and groups.</summary>
public sealed class ScreensTests : IDisposable
{
    readonly string _dir = Path.Combine(Path.GetTempPath(), "deskchin-test-" + Guid.NewGuid().ToString("N")); public void Dispose() { if (Directory.Exists(_dir)) Directory.Delete(_dir, true); }

    static Grid Hd(int left, int top = 0) => new(left, top, 1920, 1032, 76, 100, 14, 2);
    static readonly Grid Tall = new(3840, -300, 1080, 1872, 76, 100, 14, 2), Laptop = new(0, 312, 1366, 720, 76, 100, 14, 2);
    static Grid[] Desk(int d) => d switch { 0 => [Hd(0), Hd(1920)], 1 => [Laptop, Hd(1366)], 2 => [Hd(0), Hd(1920), Hd(3840)], 3 => [Hd(0), Hd(1920), Tall], _ => [Hd(0), Hd(1920), Hd(3840), Hd(5760)] };
    static DesktopIcon Icon(string id, Category c, bool pinned = false, int x = 14, int y = 2) => new(id, id, $@"C:\{id}.lnk", IconKind.Shortcut, x, y) { Category = c, Pinned = pinned };
    static List<DesktopIcon> Icons(int n) => Enumerable.Range(0, n).Select(i => Icon($"id{i}", (Category)(i * 7 % 19))).ToList();
    static int ScreenOf(Grid[] desk, Spot s) => Array.FindIndex(desk, g => g.Contains(s));
    static void Sound(Grid[] desk, int count, IReadOnlyDictionary<string, Spot> placed)
    {
        Assert.Equal(count, placed.Count); Assert.All(placed.Values, s => Assert.True(ScreenOf(desk, s) >= 0, $"{s} is off screen")); var all = placed.Values.ToList();
        for (var a = 0; a < all.Count; a++) for (var b = a + 1; b < all.Count; b++) Assert.False(desk[0].Overlap(all[a], all[b]), $"{all[a]} overlaps {all[b]}");
    }

    public static TheoryData<LayoutKind, int, int> Cases()
    {
        var data = new TheoryData<LayoutKind, int, int>();
        for (var d = 0; d < 5; d++) foreach (var kind in Layouts.For(Desk(d).Length)) foreach (var n in new[] { 1, 3, 19, 60, 160 }) data.Add(kind, d, n);
        return data;
    }

    [Theory, MemberData(nameof(Cases))]
    public void Every_icon_gets_its_own_place_on_some_monitor(LayoutKind kind, int d, int n) { for (var main = 0; main < Desk(d).Length; main++) Sound(Desk(d), n, Layouts.Arrange(kind, Icons(n), Desk(d), main)); }

    [Fact] public void Three_sides_on_one_monitor_touch_left_top_and_right()
    {
        var g = Hd(0); var p = Layouts.Arrange(LayoutKind.ThreeSides, Icons(19), g).Values.ToList(); int left = g.At(0, 0).X, right = g.At(g.Columns - 1, 0).X, top = g.At(0, 0).Y;
        Assert.All(p, s => Assert.True(s.X == left || s.X == right || s.Y == top)); Assert.Equal(p.Count(s => s.X == left), p.Count(s => s.X == right), 2d);
        var dock = p.Where(s => s.X != left && s.X != right).ToList(); Assert.True(dock.Count >= p.Count(s => s.X == left)); Assert.InRange(Math.Abs(dock.Min(s => s.X) - left - (right - dock.Max(s => s.X))), 0, 76);
    }

    [Fact] public void Three_sides_over_two_monitors_use_the_outer_edges_and_split_the_dock()
    {
        var d = Desk(0); var p = Layouts.Arrange(LayoutKind.WideThreeSides, Icons(24), d).Values.ToList(); int left = d[0].At(0, 0).X, right = d[1].At(24, 0).X;
        var dock = p.Where(s => s.X != left && s.X != right).ToList(); Assert.All(dock, s => Assert.Equal(2, s.Y)); Assert.Contains(p, s => s.X == left); Assert.Contains(p, s => s.X == right);
        Assert.InRange(dock.Count(s => s.X < 1920) - dock.Count(s => s.X >= 1920), -1, 1); Assert.Contains(d[0].At(24, 0), dock); Assert.Contains(d[1].At(0, 0), dock);      // no hole at the gap
    }

    [Fact] public void Clear_main_leaves_the_main_monitor_empty()
    {
        Assert.All(Layouts.Arrange(LayoutKind.ClearMain, Icons(40), Desk(0), 0).Values, s => Assert.True(s.X >= 1920)); Assert.All(Layouts.Arrange(LayoutKind.ClearMain, Icons(40), Desk(0), 1).Values, s => Assert.True(s.X < 1920));
        var three = Layouts.Arrange(LayoutKind.ClearMain, Icons(40), Desk(2), 0).Values.Select(s => ScreenOf(Desk(2), s)).ToList(); Assert.DoesNotContain(1, three); Assert.Contains(0, three); Assert.Contains(2, three);
    }

    [Fact] public void Work_play_and_files_go_to_their_monitors()
    {
        DesktopIcon[] icons = [Icon("word", Category.Office), Icon("cad", Category.Engineering), Icon("chat", Category.Chat), Icon("game", Category.Games), Icon("pdf", Category.Documents), Icon("7z", Category.Tools)];
        string On(LayoutKind k, int d, int main) => string.Concat(Layouts.Arrange(k, icons, Desk(d), main).OrderBy(p => Array.FindIndex(icons, i => i.Id == p.Key)).Select(p => ScreenOf(Desk(d), p.Value)));
        Assert.Equal("001100", On(LayoutKind.WorkAndPlay, 0, 0)); Assert.Equal("110011", On(LayoutKind.WorkAndPlay, 0, 1)); Assert.Equal("000010", On(LayoutKind.AppsAndFiles, 0, 0)); Assert.Equal("112200", On(LayoutKind.OneJobEach, 2, 1));
    }

    [Fact] public void Inner_edges_face_the_middle()
    {
        Assert.All(Layouts.Arrange(LayoutKind.InnerEdges, Icons(16), Desk(0)).Values, s => Assert.InRange(s.X, 1824, 1996)); var three = Layouts.Arrange(LayoutKind.InnerEdges, Icons(16), Desk(2)).Values;
        Assert.All(three, s => Assert.True(s.X == Desk(2)[0].At(24, 0).X || s.X == Desk(2)[2].At(0, 0).X));
    }

    // ---- groups ----
    [Fact] public void Each_group_gets_its_own_row()
    {
        var icons = new[] { Category.Engineering, Category.Chat, Category.Documents }.SelectMany(c => Enumerable.Range(0, 4).Select(i => Icon($"{c}{i}", c))).ToList(); var p = Layouts.Arrange(LayoutKind.GroupRows, icons, Hd(0));
        Assert.Equal(3, icons.GroupBy(i => i.Group).Select(g => Assert.Single(g.Select(i => p[i.Id].Y).Distinct())).Distinct().Count()); Assert.Equal(2, p["Chat0"].Y);             // chat comes before engineering until the user says otherwise
    }

    [Fact] public void The_users_groups_win_over_what_was_recognised()
    {
        var g = new Grouping(); var mine = g.Add(" دانشگاه "); Assert.Equal("دانشگاه", mine.Name); Assert.Equal(mine.Id, g.All()[0]);
        var pdf = new DesktopIcon("a", "a", @"C:\a.pdf", IconKind.File, 0, 0) { Category = Category.Documents }; var other = pdf with { Id = "b", Name = "b", Path = @"C:\b.PDF" }; var chat = Icon("t", Category.Chat);
        g.Types[".pdf"] = mine.Id; g.Icons["b"] = nameof(Category.Archives); g.Icons["t"] = mine.Id; var r = g.Apply([pdf, other, chat]);
        Assert.Equal([mine.Id, "Archives", mine.Id], r.Select(i => i.Group)); Assert.Equal(Category.Chat, r[2].Category); Assert.Equal(0, r[0].Rank);
        g.Remove(mine.Id); Assert.Equal(["Documents", "Archives", "Chat"], g.Apply([pdf, other, chat]).Select(i => i.Group)); Assert.Empty(g.Types);
    }

    [Fact] public void Group_order_decides_the_rows()
    {
        var g = new Grouping(); g.Place("Documents", "System", false); g.Place("Chat", "Documents", true); Assert.Equal(["Documents", "Chat", "System"], g.All().Take(3));
        var p = Layouts.Arrange(LayoutKind.GroupRows, g.Apply([Icon("s", Category.System), Icon("c", Category.Chat), Icon("d", Category.Documents)]), Hd(0)); Assert.Equal([2, 102, 202], new[] { p["d"].Y, p["c"].Y, p["s"].Y });
    }

    // ---- the user's own layouts ----
    static Preset Own(params PresetArea[] areas) => new("p", "mine", 2, [.. areas]);

    [Fact] public void Areas_take_the_groups_they_ask_for_and_the_rest_goes_to_the_open_one()
    {
        var d = Desk(0); var p = Layouts.Arrange(Own(PresetArea.Of(0, d[0], 0, 0, 1, 10) with { Groups = ["Chat"] }, PresetArea.Of(1, d[1], 24, 0, 1, 10)), [Icon("c", Category.Chat), Icon("g", Category.Games), Icon("o", Category.Office)], d);
        Assert.Equal(d[0].At(0, 0).X, p["c"].X); Assert.Equal(d[1].At(24, 0).X, p["g"].X); Assert.Equal(d[1].At(24, 0).X, p["o"].X);
    }

    [Fact] public void Groups_without_an_area_stay_put_and_nobody_lands_on_them()
    {
        var d = Desk(0); var p = Layouts.Arrange(Own(PresetArea.Of(0, d[0], 0, 0, 3, 1) with { Groups = ["Chat"], Fill = Fill.Start }), [Icon("c", Category.Chat, x: 900, y: 500), Icon("g", Category.Games)], d);
        Assert.Equal(d[0].At(1, 0), Assert.Single(p).Value);
    }

    [Theory, InlineData(Fill.Centre), InlineData(Fill.Start), InlineData(Fill.Spread), InlineData(Fill.Lines)]
    public void Every_fill_stays_inside_and_overflow_still_finds_room(Fill fill)
    {
        foreach (var (c, r, w, h) in new[] { (0, 0, 25, 1), (24, 0, 1, 10), (5, 3, 8, 4), (3, 8, 12, 2), (2, 2, 2, 6) })
            foreach (var n in new[] { 1, 2, 7, 12, 30 })
            {
                var d = Desk(0); var p = Layouts.Arrange(Own(PresetArea.Of(1, d[1], c, r, w, h) with { Fill = fill }), Icons(n), d); Sound(d, n, p);
                if (n <= w * h) Assert.All(p.Values, s => { Assert.InRange(s.X, d[1].At(c, 0).X, d[1].At(c + w - 1, 0).X); Assert.InRange(s.Y, d[1].At(0, r).Y, d[1].At(0, r + h - 1).Y); });
            }
    }

    [Fact] public void An_area_keeps_its_edge_at_another_resolution()
    {
        var right = PresetArea.Of(0, Hd(0), 24, 0, 1, 10); var small = right.Cells(Laptop); Assert.Equal((Laptop.Columns - 1, 0, 1, Laptop.Rows), small); Assert.Equal((24, 0, 1, 10), right.Cells(Hd(0))); Assert.Equal((32, 0, 1, 13), right.Cells(new(0, 0, 2560, 1392, 76, 100, 14, 2)));
    }

    [Fact] public void Own_layouts_are_saved_replaced_and_survive_a_damaged_file()
    {
        var s = new PresetStore(_dir); s.Save(Own(PresetArea.Of(0, Hd(0), 0, 0, 1, 10) with { Groups = ["Chat"], Fill = Fill.Spread })); s.Save(Own() with { Id = "q", Name = "دومی" }); s.Save(s.All[0] with { Name = "new" });
        var again = new PresetStore(_dir); Assert.Equal(["new", "دومی"], again.All.Select(p => p.Name)); Assert.Equal((Fill.Spread, "Chat"), (again.All[0].Areas[0].Fill, again.All[0].Areas[0].Groups[0])); again.Delete("p"); Assert.Single(new PresetStore(_dir).All);
        File.WriteAllText(Path.Combine(_dir, "layouts.json"), "[{oops"); Assert.Empty(new PresetStore(_dir).All); Assert.True(File.Exists(Path.Combine(_dir, "layouts.json.broken")));
    }
}
