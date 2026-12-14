using System.Windows;
using System.Windows.Input;
using Deskchin.App;
using Deskchin.Core;
using Deskchin.Shared;
using Deskchin.Shell;
using Grid = Deskchin.Core.Grid;
using Point = System.Windows.Point;
namespace Deskchin.Tests;

/// <summary>Draws, moves and resizes areas the way a mouse or keyboard would, on two imagined monitors. No window opens.</summary>
public sealed class MakerTests
{
    const double Zoom = .25;                                                                              // the map is 960 wide for 3840 px of desktop
    static readonly Grid Left = new(0, 0, 1920, 1032, 76, 100, 14, 2), Right = Left with { Left = 1920 };
    static readonly Stage Two = new([new(Left, new(0, 0, 1920, 1080), default, true), new(Right, new(1920, 0, 1920, 1080), new(1920, 0), false)], [0, 0], 0, [], true);

    static void On(Action<AreaCanvas> test, params PresetArea[] areas)
    {
        Exception? error = null;
        var t = new Thread(() =>
        {
            try
            {
                var map = new DesktopMap(); map.Show(null!, Two, new Dictionary<string, Spot>(), default, null, false); var canvas = new AreaCanvas();
                foreach (var e in new FrameworkElement[] { map, canvas }) { e.Measure(new(960, 270)); e.Arrange(new(0, 0, 960, 270)); }
                canvas.Edit(map, Two, areas); test(canvas);
            }
            catch (Exception e) { error = e; }
        });
        t.SetApartmentState(ApartmentState.STA); t.Start(); t.Join(); if (error is not null) throw new Xunit.Sdk.XunitException(error.ToString());
    }

    /// <summary>The middle of a cell, as a point on the map.</summary>
    static Point Cell(int screen, int column, int row) => new((screen * 1920 + column * 76 + 38) * Zoom, (row * 100 + 50) * Zoom);
    static void Drag(AreaCanvas c, Point from, Point to) { c.Down(from); c.Drag(new((from.X + to.X) / 2, (from.Y + to.Y) / 2)); c.Drag(to); c.Up(); }
    static (int, int, int, int, int) Where(PresetArea a) { var (c, r, w, h) = a.Cells(Two.Grids[a.Screen]); return (a.Screen, c, r, w, h); }

    [Fact] public void Dragging_on_the_empty_desktop_draws_an_area() => On(c =>
    {
        Drag(c, Cell(1, 6, 7), Cell(1, 2, 3)); Assert.Equal((1, 2, 3, 5, 5), Where(Assert.Single(c.Areas))); Assert.Equal((0, 1), (c.Selected, c.Screen));
    });

    [Fact] public void A_plain_click_draws_nothing() => On(c => { c.Down(Cell(0, 5, 5)); c.Up(); Assert.Empty(c.Areas); });

    [Fact] public void An_area_never_stretches_over_two_monitors() => On(c => { Drag(c, Cell(0, 20, 2), Cell(1, 5, 4)); Assert.Equal((0, 20, 2, 5, 3), Where(Assert.Single(c.Areas))); });

    [Fact] public void Dragging_an_area_moves_it_also_to_the_other_monitor() => On(c =>
    {
        Drag(c, Cell(0, 3, 3), Cell(0, 8, 5)); Assert.Equal((0, 7, 4, 3, 3), Where(c.Areas[0]));
        Drag(c, Cell(0, 8, 5), Cell(1, 10, 5)); Assert.Equal((1, 9, 4, 3, 3), Where(c.Areas[0])); Assert.Equal(["Games"], c.Areas[0].Groups); Assert.Equal(Fill.Lines, c.Areas[0].Fill);
    }, PresetArea.Of(0, Left, 2, 2, 3, 3) with { Groups = ["Games"], Fill = Fill.Lines });

    [Fact] public void Dragging_an_edge_or_corner_resizes() => On(c =>
    {
        Drag(c, new(10 * 76 * Zoom - 2, 350 * Zoom), Cell(0, 14, 3)); Assert.Equal((0, 5, 2, 10, 3), Where(c.Areas[0]));
        Drag(c, new(5 * 76 * Zoom + 2, 200 * Zoom + 2), Cell(0, 3, 0)); Assert.Equal((0, 3, 0, 12, 5), Where(c.Areas[0]));
        Drag(c, new(3 * 76 * Zoom + 2, 250 * Zoom), Cell(0, 22, 2)); Assert.Equal((0, 14, 0, 1, 5), Where(c.Areas[0]));                           // never turned inside out
    }, PresetArea.Of(0, Left, 5, 2, 5, 3));

    [Fact] public void The_keyboard_can_do_all_of_it() => On(c =>
    {
        Assert.True(c.Press(Key.Space, false)); Assert.Equal(0, c.Selected);
        c.Press(Key.Right, false); Assert.Equal((1, 0, 0, 2, 2), Where(c.Areas[0])); c.Press(Key.Left, false); Assert.Equal((0, 23, 0, 2, 2), Where(c.Areas[0]));
        c.Press(Key.Down, true); c.Press(Key.Down, false); Assert.Equal((0, 23, 1, 2, 3), Where(c.Areas[0])); c.Press(Key.Right, true); Assert.Equal(2, Where(c.Areas[0]).Item4);
        c.Press(Key.Delete, false); Assert.Single(c.Areas); Assert.False(c.Press(Key.A, false));
    }, PresetArea.Of(0, Left, 23, 0, 2, 2), PresetArea.Of(1, Right, 5, 5, 1, 1));
}
