using Deskchin.Core;
using Deskchin.Shared;
namespace Deskchin.Platforms;

/// <summary>One cell of one monitor's grid.</summary>
readonly record struct Seat(int Screen, int Column, int Row);

/// <summary>Seats icons in the cells of a desktop that has a fixed grid: one icon in each cell.</summary>
static class Cells
{
    /// <param name="spots">In order of importance: the first one to ask for a cell gets it, the next one gets the nearest free cell.</param>
    public static Dictionary<string, Seat> Settle(IEnumerable<KeyValuePair<string, Spot>> spots, IReadOnlyList<Screen> screens, Func<Spot, int> screenOf)
    {
        var result = new Dictionary<string, Seat>(); var taken = new HashSet<Seat>(); var waiting = new List<(string Id, Seat Want)>();
        foreach (var (id, spot) in spots) { var n = screenOf(spot); var (c, r) = screens[n].Grid.CellOf(spot); var seat = new Seat(n, c, r); if (taken.Add(seat)) result[id] = seat; else waiting.Add((id, seat)); }
        foreach (var (id, want) in waiting) if (Nearest(want, screens, taken) is { } seat) { taken.Add(seat); result[id] = seat; }
        return result;
    }

    static Seat? Nearest(Seat want, IReadOnlyList<Screen> screens, HashSet<Seat> taken)
    {
        foreach (var n in Enumerable.Range(0, screens.Count).OrderBy(n => Math.Abs(n - want.Screen)))
        {
            Seat? best = null; var near = int.MaxValue; var g = screens[n].Grid;
            for (var c = 0; c < g.Columns; c++) for (var r = 0; r < g.Rows; r++) { var d = (c - want.Column) * (c - want.Column) + (r - want.Row) * (r - want.Row); if (d < near && !taken.Contains(new(n, c, r))) { near = d; best = new(n, c, r); } }
            if (best is not null) return best;
        }
        return null;
    }

    /// <summary>Gives icons without a known place the free cells, column by column or row by row.</summary>
    public static void Fill(Dictionary<string, Seat> seats, IReadOnlyList<string> missing, int screen, Grid g, bool byRow, bool fromRight)
    {
        var taken = seats.Values.ToHashSet(); var at = 0;
        foreach (var id in missing)
        {
            for (; at < g.Capacity && !seats.ContainsKey(id); at++)
            {
                int c = byRow ? at % g.Columns : at / g.Rows, r = byRow ? at / g.Columns : at % g.Rows; var seat = new Seat(screen, fromRight ? g.Columns - 1 - c : c, r);
                if (taken.Add(seat)) seats[id] = seat;
            }
            seats.TryAdd(id, new(screen, 0, 0));                                                        // more icons than cells: they pile up, as they do on the desktop
        }
    }
}
