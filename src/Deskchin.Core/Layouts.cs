namespace Deskchin.Core;

public enum LayoutKind { Columns, Groups, Zones, Minimal, Dock, Frame, Circle, Heart }

/// <summary>
/// Decides where each icon goes. Same input, same output. Icons never overlap, never leave the
/// work area, and pinned icons stay put. If the screen is full, the icons that do not fit are left out.
/// </summary>
public static class Layouts
{
    /// <summary>Circle and Heart place icons between grid cells, so Windows' "Align icons to grid" must be off.</summary>
    public static bool IsFreeform(LayoutKind kind) => kind is LayoutKind.Circle or LayoutKind.Heart;

    public static IReadOnlyDictionary<string, Spot> Arrange(LayoutKind kind, IEnumerable<DesktopIcon> icons, Grid grid)
    {
        var all = icons.ToList();
        var pinned = all.Where(i => i.Pinned).Select(i => new Spot(i.X, i.Y)).ToList();
        var moving = all.Where(i => !i.Pinned).OrderBy(i => i.Category).ThenBy(i => i.Name, StringComparer.OrdinalIgnoreCase).ThenBy(i => i.Id, StringComparer.Ordinal).ToList();
        if (moving.Count == 0) return new Dictionary<string, Spot>();

        var wanted = kind switch
        {
            LayoutKind.Groups => Groups(moving, grid),
            LayoutKind.Zones => Zones(moving, grid),
            LayoutKind.Minimal => Rows(moving, grid, 0.6, r => (grid.Rows - r) / 2),
            LayoutKind.Dock => Rows(moving, grid, 0.75, r => grid.Rows - r),
            LayoutKind.Frame => Frame(moving, grid),
            LayoutKind.Circle => Curve(moving, grid, CirclePoint),
            LayoutKind.Heart => Curve(moving, grid, HeartPoint),
            _ => Columns(moving, grid),
        };
        var placed = Settle(moving, wanted, pinned, grid);
        if (placed.Count == moving.Count || !IsFreeform(kind)) return placed;
        // A crowded shape wastes the space between cells. Snapping it to the grid makes room for everyone.
        var snapped = Settle(moving, wanted.Select(grid.Snap).ToList(), pinned, grid);
        return snapped.Count > placed.Count ? snapped : placed;
    }

    static List<Spot> Columns(List<DesktopIcon> icons, Grid g) => icons.Select((_, i) => g.At(i / g.Rows, i % g.Rows)).ToList();

    /// <summary>Each category is a compact block; blocks sit on shelves with an empty cell between them.</summary>
    static List<Spot> Groups(List<DesktopIcon> icons, Grid g)
    {
        var blocks = icons.GroupBy(i => i.Category).Select(x => x.ToList()).ToList();
        var singles = blocks.Where(b => b.Count == 1).ToList();
        if (singles.Count > 1) { blocks = blocks.Where(b => b.Count > 1).Append(singles.SelectMany(b => b).ToList()).ToList(); }   // lone icons share one block

        foreach (var gap in new[] { 1, 0 })
        {
            var spots = new Dictionary<string, Spot>(); int column = 0, row = 0, shelf = 0; var fits = true;
            foreach (var block in blocks)
            {
                var width = Math.Min(g.Columns, block.Count <= 3 ? 1 : block.Count <= 8 ? 2 : (int)Math.Ceiling(Math.Sqrt(block.Count)));
                var height = (block.Count + width - 1) / width;
                if (column + width > g.Columns) { column = 0; row += shelf + gap; shelf = 0; }
                if (row + height > g.Rows) { fits = false; break; }
                for (var i = 0; i < block.Count; i++) spots[block[i].Id] = g.At(column + i % width, row + i / width);
                column += width + gap; shelf = Math.Max(shelf, height);
            }
            if (fits) return icons.Select(i => spots[i.Id]).ToList();
        }
        return Columns(icons, g);
    }

    /// <summary>Everyday apps top left, people and media top right, files bottom left, the rest bottom right.</summary>
    static List<Spot> Zones(List<DesktopIcon> icons, Grid g)
    {
        static int Corner(Category c) => c switch
        {
            Category.Chat or Category.Media or Category.Games => 1,
            Category.Folders or Category.Files => 2,
            Category.Tools or Category.Other => 3,
            _ => 0,
        };
        var spots = new Dictionary<string, Spot>();
        foreach (var zone in icons.GroupBy(i => Corner(i.Category)))
        {
            var items = zone.ToList(); int halfRows = Math.Max(1, g.Rows / 2), halfColumns = Math.Max(1, g.Columns / 2);
            var width = Math.Clamp((int)Math.Ceiling(Math.Sqrt(items.Count * 1.2)), Math.Min(halfColumns, (items.Count + halfRows - 1) / halfRows), halfColumns);
            for (var i = 0; i < items.Count; i++)
            {
                int c = i % width, r = Math.Min(i / width, g.Rows - 1);
                spots[items[i].Id] = g.At(zone.Key is 1 or 3 ? g.Columns - 1 - c : c, zone.Key >= 2 ? g.Rows - 1 - r : r);
            }
        }
        return icons.Select(i => spots[i.Id]).ToList();
    }

    /// <summary>Centred rows. Every row is as full as the others, so the block stays symmetrical.</summary>
    static List<Spot> Rows(List<DesktopIcon> icons, Grid g, double share, Func<int, int> firstRow)
    {
        var most = Math.Max(1, (int)(g.Columns * share)); var rows = (icons.Count + most - 1) / most;
        if (rows > g.Rows) { most = g.Columns; rows = Math.Min(g.Rows, (icons.Count + most - 1) / most); }
        var spots = new List<Spot>(); var start = Math.Max(0, firstRow(rows)); var left = icons.Count;
        for (var r = 0; r < rows && left > 0; r++)
        {
            var inRow = Math.Min(most, (left + (rows - r) - 1) / (rows - r)); var from = (g.Columns - inRow) / 2;
            for (var c = 0; c < inRow; c++) spots.Add(g.At(from + c, start + r));
            left -= inRow;
        }
        while (spots.Count < icons.Count) spots.Add(g.At(0, 0));
        return spots;
    }

    /// <summary>Spread evenly around the edge, then around the next ring inwards.</summary>
    static List<Spot> Frame(List<DesktopIcon> icons, Grid g)
    {
        var spots = new List<Spot>();
        for (var ring = 0; spots.Count < icons.Count; ring++)
        {
            var cells = Ring(g, ring); if (cells.Count == 0) break;
            var take = Math.Min(cells.Count, icons.Count - spots.Count);
            for (var i = 0; i < take; i++) spots.Add(cells[(int)((long)i * cells.Count / take)]);
        }
        while (spots.Count < icons.Count) spots.Add(g.At(0, 0));
        return spots;
    }

    static List<Spot> Ring(Grid g, int inset)
    {
        int l = inset, t = inset, r = g.Columns - 1 - inset, b = g.Rows - 1 - inset; var cells = new List<Spot>();
        if (l > r || t > b) return cells;
        for (var c = l; c <= r; c++) cells.Add(g.At(c, t));
        for (var y = t + 1; y <= b; y++) cells.Add(g.At(r, y));
        if (b > t) for (var c = r - 1; c >= l; c--) cells.Add(g.At(c, b));
        if (r > l) for (var y = b - 1; y > t; y--) cells.Add(g.At(l, y));
        return cells;
    }

    static (double X, double Y) CirclePoint(double t) => (Math.Sin(t * 2 * Math.PI), -Math.Cos(t * 2 * Math.PI));
    static (double X, double Y) HeartPoint(double t)
    {
        var a = t * 2 * Math.PI; var s = Math.Sin(a);
        return (s * s * s, -(13 * Math.Cos(a) - 5 * Math.Cos(2 * a) - 2 * Math.Cos(3 * a) - Math.Cos(4 * a) + 2.5) / 14.6);
    }

    /// <summary>Equal steps along a closed curve. Icons that do not fit on it go on a smaller copy inside.</summary>
    static List<Spot> Curve(List<DesktopIcon> icons, Grid g, Func<double, (double X, double Y)> shape)
    {
        double halfHeight = (g.Height - g.CellHeight) / 2.0, halfWidth = (g.Width - g.CellWidth) / 2.0;
        double full = Math.Min(halfHeight, halfWidth), centreX = g.Left + halfWidth + g.OffsetX, centreY = g.Top + halfHeight + g.OffsetY;
        var spots = new List<Spot>(); var step = Math.Max(g.CellWidth, g.CellHeight) * 1.12;
        for (var ring = 0; spots.Count < icons.Count && ring < 12; ring++)
        {
            var radius = ring == 0 ? full : full - ring * step * 1.15; if (radius < step * 0.5) break;
            var points = Trace(shape, radius); var length = points[^1].Along; var left = icons.Count - spots.Count;
            if (ring == 0 && length / left > step * 1.9) { radius = Math.Max(step, radius * step * 1.9 * left / length); points = Trace(shape, radius); length = points[^1].Along; }   // few icons: draw the shape smaller so it still reads
            var take = Math.Min(left, Math.Max(1, (int)(length / step)));
            for (var i = 0; i < take; i++) { var p = At(points, length * i / take); spots.Add(g.Clamp(centreX + p.X, centreY + p.Y)); }
        }
        while (spots.Count < icons.Count) spots.Add(g.Clamp(centreX, centreY));
        return spots;
    }

    static List<(double Along, double X, double Y)> Trace(Func<double, (double X, double Y)> shape, double radius)
    {
        const int Steps = 720; var points = new List<(double, double, double)>(Steps + 1); double along = 0, lastX = 0, lastY = 0;
        for (var i = 0; i <= Steps; i++)
        {
            var (x, y) = shape((double)i / Steps); x *= radius; y *= radius;
            if (i > 0) along += Math.Sqrt((x - lastX) * (x - lastX) + (y - lastY) * (y - lastY));
            points.Add((along, x, y)); lastX = x; lastY = y;
        }
        return points;
    }

    static (double X, double Y) At(List<(double Along, double X, double Y)> points, double along)
    {
        var i = points.FindIndex(p => p.Along >= along); if (i <= 0) return (points[0].X, points[0].Y);
        var (a, b) = (points[i - 1], points[i]); var k = b.Along > a.Along ? (along - a.Along) / (b.Along - a.Along) : 0;
        return (a.X + (b.X - a.X) * k, a.Y + (b.Y - a.Y) * k);
    }

    /// <summary>Gives every icon its wanted spot, or the nearest free grid cell when that spot is taken.</summary>
    static Dictionary<string, Spot> Settle(List<DesktopIcon> icons, List<Spot> wanted, List<Spot> pinned, Grid g)
    {
        var taken = new List<Spot>(pinned); var result = new Dictionary<string, Spot>(); var homeless = new List<(DesktopIcon Icon, Spot Wanted)>();
        for (var i = 0; i < icons.Count; i++)
        {
            if (g.Contains(wanted[i]) && !taken.Any(t => g.Overlap(t, wanted[i]))) { taken.Add(wanted[i]); result[icons[i].Id] = wanted[i]; }
            else homeless.Add((icons[i], wanted[i]));
        }
        if (homeless.Count == 0) return result;
        var cells = Enumerable.Range(0, g.Columns).SelectMany(c => Enumerable.Range(0, g.Rows).Select(r => g.At(c, r))).ToList();
        foreach (var (icon, want) in homeless)
        {
            Spot? best = null; var near = long.MaxValue;
            foreach (var cell in cells)
            {
                long dx = cell.X - want.X, dy = cell.Y - want.Y, d = dx * dx + dy * dy;
                if (d < near && !taken.Any(t => g.Overlap(t, cell))) { near = d; best = cell; }
            }
            if (best is { } spot) { taken.Add(spot); result[icon.Id] = spot; }
        }
        return result;
    }
}
