using Deskchin.App;
using Deskchin.Core;
using Deskchin.Shared;
using Deskchin.Shell;
namespace Deskchin.Tests;

public sealed class StageTests
{
    static Screen Display(int left, bool main = false) => new(new Grid(left, 0, 1920, 1032, 76, 100, 14, 2), new(left, 0, 1920, 1080), new(left, 0), main);
    static DesktopIcon At(int x) => new($"{x}", "i", "i", IconKind.File, x, 2);
    static DesktopState Desktop(params Screen[] screens) => new([At(14), At(1934), At(3854)], screens, 48, 0);

    [Fact] public void Missing_monitors_are_imagined_around_the_main_one()
    {
        var two = Stage.Of(Desktop(Display(0, true)), 2); Assert.False(two.Real); Assert.Equal([0, 1920], two.Screens.Select(s => s.Bounds.Left)); Assert.Equal(0, two.Main);
        var three = Stage.Of(Desktop(Display(0, true)), 3); Assert.Equal([-1920, 0, 1920], three.Screens.Select(s => s.Bounds.Left)); Assert.Equal(1, three.Main); Assert.Equal([0, 0, 0], three.Source); Assert.Equal(new Area(-1920, 0, 5760, 1080), three.Bounds);
        Assert.Equal([-1920, 0, 1920], three.Grids.Select(g => g.Left));
    }

    [Fact] public void Two_monitors_with_the_main_on_the_right_get_a_third()
    {
        var s = Stage.Of(Desktop(Display(0), Display(1920, true)), 3); Assert.False(s.Real); Assert.Equal([-1920, 0, 1920], s.Screens.Select(x => x.Bounds.Left)); Assert.Equal(2, s.Main); Assert.Equal([1, 0, 1], s.Source);
    }

    [Fact] public void Fewer_monitors_means_the_main_one_and_its_neighbour()
    {
        var all = Desktop(Display(0), Display(1920, true), Display(3840)); var one = Stage.Of(all, 1); Assert.True(one.Real); Assert.Equal([1], one.Source); Assert.Equal("1934", Assert.Single(one.Icons).Id);
        var two = Stage.Of(all, 2); Assert.Equal([1, 2], two.Source); Assert.Equal(0, two.Main); Assert.Equal(2, two.Icons.Count); Assert.True(Stage.Of(all, 3).Real);
    }

    [Fact] public void Every_layout_works_on_imagined_monitors()
    {
        var state = Desktop(Display(0, true));
        foreach (var n in new[] { 1, 2, 3 }) { var s = Stage.Of(state, n); foreach (var k in Layouts.For(n)) { var plan = Layouts.Arrange(k, s.Icons, s.Grids, s.Main); Assert.Equal(3, plan.Values.Distinct().Count()); Assert.All(plan.Values, p => Assert.Contains(s.Screens, x => x.Bounds.Contains(p.X, p.Y))); } }
    }

    [Fact] public void Counting_tells_what_each_area_gets_and_what_stays()
    {
        var g = Display(0).Grid; DesktopIcon In(string id, string group, bool pinned = false) => At(14) with { Id = id, Group = group, Pinned = pinned };
        var icons = new[] { In("a", "Games"), In("b", "Games"), In("c", "Chat"), In("d", "Office"), In("e", "Games", true) }; var games = PresetArea.Of(0, g, 0, 0, 2, 5) with { Groups = ["Games"] }; var gone = new PresetArea(4, 0, 0, 1, 1) { Groups = ["Chat"] };
        var (each, stay) = Layouts.Count(new("x", "x", 1, [games, gone]), icons, [g]); Assert.Equal([2, 0], each); Assert.Equal(2, stay);
        (each, stay) = Layouts.Count(new("x", "x", 1, [games, PresetArea.Of(0, g, 5, 0, 2, 5)]), icons, [g]); Assert.Equal([2, 2], each); Assert.Equal(0, stay);
    }
}
