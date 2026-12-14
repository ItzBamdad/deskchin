using Deskchin.Core;
namespace Deskchin.Tests;

public class LayoutTests
{
    static readonly Grid FullHd = new(0, 0, 1920, 1032, 76, 100, 14, 2);
    static readonly Grid Scaled = new(2560, 0, 2560, 1392, 114, 150, 21, 3);      // 150 % scaling, second in the desktop's coordinates
    static readonly Grid Small = new(0, 40, 1366, 688, 76, 100, 14, 2);

    static List<DesktopIcon> Icons(int count, int pinned = 0) => Enumerable.Range(0, count).Select(i =>
        new DesktopIcon($"id{i}", $"App {i}", $@"C:\app{i}.lnk", IconKind.Shortcut, 14 + 76 * (i / 10), 2 + 100 * (i % 10)) { Category = (Category)(i * 7 % 19), Pinned = i < pinned }).ToList();

    public static TheoryData<LayoutKind, int, int> Cases()
    {
        var data = new TheoryData<LayoutKind, int, int>();
        foreach (var kind in Layouts.For(1)) foreach (var count in new[] { 1, 2, 5, 19, 40, 75 }) foreach (var grid in new[] { 0, 1, 2 }) data.Add(kind, count, grid);
        return data;
    }
    static Grid Pick(int g) => g switch { 0 => FullHd, 1 => Scaled, _ => Small };

    [Theory, MemberData(nameof(Cases))]
    public void Places_every_icon_on_screen_without_overlap(LayoutKind kind, int count, int g)
    {
        var grid = Pick(g); var placed = Layouts.Arrange(kind, Icons(count), grid);
        Assert.Equal(count, placed.Count);
        Assert.All(placed.Values, s => Assert.True(grid.Contains(s), $"{s} is off screen"));
        var spots = placed.Values.ToList();
        for (var a = 0; a < spots.Count; a++) for (var b = a + 1; b < spots.Count; b++) Assert.False(grid.Overlap(spots[a], spots[b]), $"{spots[a]} overlaps {spots[b]}");
    }

    [Theory, MemberData(nameof(Cases))]
    public void Same_icons_in_any_order_give_the_same_layout(LayoutKind kind, int count, int g)
    {
        var icons = Icons(count); var first = Layouts.Arrange(kind, icons, Pick(g)); icons.Reverse();
        Assert.Equal(first.OrderBy(p => p.Key), Layouts.Arrange(kind, icons, Pick(g)).OrderBy(p => p.Key));
    }

    [Theory, InlineData(LayoutKind.Columns), InlineData(LayoutKind.ThreeSides), InlineData(LayoutKind.GroupRows), InlineData(LayoutKind.Groups), InlineData(LayoutKind.Zones), InlineData(LayoutKind.Minimal), InlineData(LayoutKind.Dock), InlineData(LayoutKind.Frame), InlineData(LayoutKind.Circle), InlineData(LayoutKind.Heart)]
    public void Pinned_icons_stay_and_nobody_lands_on_them(LayoutKind kind)
    {
        var icons = Icons(30, pinned: 4); var placed = Layouts.Arrange(kind, icons, FullHd);
        Assert.Equal(26, placed.Count);
        foreach (var pin in icons.Where(i => i.Pinned)) { Assert.DoesNotContain(pin.Id, placed.Keys); Assert.All(placed.Values, s => Assert.False(FullHd.Overlap(s, new Spot(pin.X, pin.Y)))); }
    }

    [Theory, InlineData(LayoutKind.Columns), InlineData(LayoutKind.ThreeSides), InlineData(LayoutKind.GroupRows), InlineData(LayoutKind.Groups), InlineData(LayoutKind.Zones), InlineData(LayoutKind.Minimal), InlineData(LayoutKind.Dock), InlineData(LayoutKind.Frame), InlineData(LayoutKind.Circle), InlineData(LayoutKind.Heart)]
    public void A_full_screen_fills_up_instead_of_failing(LayoutKind kind)
    {
        var placed = Layouts.Arrange(kind, Icons(Small.Capacity + 20), Small);
        Assert.True(placed.Count <= Small.Capacity); Assert.True(placed.Count > Small.Capacity / 2);
    }

    [Fact] public void No_icons_is_fine() => Assert.Empty(Layouts.Arrange(LayoutKind.Heart, [], FullHd));

    [Fact]
    public void Columns_keep_a_category_together()
    {
        var order = Layouts.Arrange(LayoutKind.Columns, Icons(26), FullHd).OrderBy(p => p.Value.X).ThenBy(p => p.Value.Y).Select(p => (int)Icons(26).First(i => i.Id == p.Key).Category).ToList();
        Assert.Equal(order.OrderBy(c => c), order);
    }

    [Fact]
    public void Dock_hugs_the_bottom_and_is_centred()
    {
        var spots = Layouts.Arrange(LayoutKind.Dock, Icons(15), FullHd).Values.ToList();
        Assert.All(spots, s => Assert.Equal(FullHd.At(0, FullHd.Rows - 1).Y, s.Y));
        var left = spots.Min(s => s.X); var right = FullHd.At(FullHd.Columns - 1, 0).X - spots.Max(s => s.X);
        Assert.InRange(Math.Abs(left - 14 - right), 0, 76);
    }

    [Fact]
    public void Zones_put_files_bottom_left_and_chat_top_right()
    {
        var icons = new[] { Category.Browser, Category.Chat, Category.Files, Category.Tools }.Select((c, i) => new DesktopIcon($"{i}", $"{c}", "", IconKind.Shortcut, 0, 0) { Category = c }).ToList();
        var p = Layouts.Arrange(LayoutKind.Zones, icons, FullHd); int right = FullHd.Columns - 1, bottom = FullHd.Rows - 1;
        Assert.Equal((FullHd.At(0, 0), FullHd.At(right, 0), FullHd.At(0, bottom), FullHd.At(right, bottom)), (p["0"], p["1"], p["2"], p["3"]));
    }
}
