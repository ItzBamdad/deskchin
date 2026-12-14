namespace Deskchin.Core;

/// <summary>The ready-made layouts. The first block is for one monitor, the second for several side by side.</summary>
public enum LayoutKind
{
    Columns, ThreeSides, GroupRows, Groups, Zones, Minimal, Dock, Frame, Circle, Heart,
    WideThreeSides, WideGroupRows, ClearMain, WorkAndPlay, AppsAndFiles, OneJobEach, AroundCentre, OuterEdges, InnerEdges, WideDock, WideFrame,
}

/// <summary>
/// Decides where each icon goes. Same input, same output. Icons never overlap, never leave the
/// work areas, and pinned icons stay put. If the screens are full, the icons that do not fit are left out.
/// </summary>
public static class Layouts
{
    /// <summary>The layouts that make sense on this many monitors, in the order to show them.</summary>
    public static IReadOnlyList<LayoutKind> For(int screens) => screens switch
    {
        <= 1 => [LayoutKind.Columns, LayoutKind.ThreeSides, LayoutKind.GroupRows, LayoutKind.Groups, LayoutKind.Zones, LayoutKind.Minimal, LayoutKind.Dock, LayoutKind.Frame, LayoutKind.Circle, LayoutKind.Heart],
        2 => [LayoutKind.WideThreeSides, LayoutKind.WideGroupRows, LayoutKind.ClearMain, LayoutKind.WorkAndPlay, LayoutKind.AppsAndFiles, LayoutKind.OuterEdges, LayoutKind.InnerEdges, LayoutKind.WideDock, LayoutKind.WideFrame],
        _ => [LayoutKind.WideThreeSides, LayoutKind.WideGroupRows, LayoutKind.ClearMain, LayoutKind.OneJobEach, LayoutKind.AroundCentre, LayoutKind.InnerEdges, LayoutKind.OuterEdges, LayoutKind.WideDock, LayoutKind.WideFrame],
    };

    /// <summary>Circle and Heart place icons between grid cells, so a setting like Windows' "Align icons to grid" must be off.</summary>
    public static bool IsFreeform(LayoutKind kind) => kind is LayoutKind.Circle or LayoutKind.Heart;

    public static IReadOnlyDictionary<string, Spot> Arrange(LayoutKind kind, IEnumerable<DesktopIcon> icons, Grid grid) => Arrange(kind, icons, [grid]);

    /// <param name="screens">The monitors to use, from left to right.</param>
    /// <param name="main">Which of them is the main display.</param>
    /// <param name="onGrid">True when the desktop cannot hold icons between its cells, so shapes are drawn on the grid.</param>
    public static IReadOnlyDictionary<string, Spot> Arrange(LayoutKind kind, IEnumerable<DesktopIcon> icons, IReadOnlyList<Grid> screens, int main = 0, bool onGrid = false)
    {
        var (moving, pinned) = Sort(icons); if (moving.Count == 0) return new Dictionary<string, Spot>();
        var field = new Field(screens); var grid = screens[main]; var centre = Centre(screens.Count, main);

        var wanted = kind switch
        {
            LayoutKind.ThreeSides => ThreeSides(moving, new([grid])),
            LayoutKind.GroupRows => GroupRows(moving, grid),
            LayoutKind.Groups => Groups(moving, grid),
            LayoutKind.Zones => Zones(moving, grid),
            LayoutKind.Minimal => Rows(moving, grid, 0.6, r => (grid.Rows - r) / 2),
            LayoutKind.Dock => Rows(moving, grid, 0.75, r => grid.Rows - r),
            LayoutKind.Frame => Frame(moving, new([grid])),
            LayoutKind.Circle => Curve(moving, grid, CirclePoint),
            LayoutKind.Heart => Curve(moving, grid, HeartPoint),
            LayoutKind.WideThreeSides => ThreeSides(moving, field),
            LayoutKind.WideGroupRows => Share(moving, screens, GroupRows),
            LayoutKind.ClearMain => Share(moving, screens.Count == 1 ? screens : screens.Where((_, i) => i != centre).ToList(), Groups),
            LayoutKind.WorkAndPlay => ByRole(moving, screens, r => r == Role.Play ? Beside(screens.Count, main) : main),
            LayoutKind.AppsAndFiles => ByRole(moving, screens, r => r == Role.File ? Beside(screens.Count, main) : main),
            LayoutKind.OneJobEach => ByRole(moving, screens, r => r switch { Role.Play => Math.Min(centre + 1, screens.Count - 1), Role.Work => centre, _ => Math.Max(centre - 1, 0) }),
            LayoutKind.AroundCentre => ThreeSides(moving, new([screens[centre]])),
            LayoutKind.OuterEdges => Sides(moving, field, false),
            LayoutKind.InnerEdges => Sides(moving, field, true),
            LayoutKind.WideDock => Across(field, moving.Count, 0, true),
            LayoutKind.WideFrame => Frame(moving, field),
            _ => Columns(moving, grid),
        };
        if (onGrid && IsFreeform(kind)) return field.Settle(moving, wanted.Select(grid.Snap).ToList(), pinned);
        var placed = field.Settle(moving, wanted, pinned);
        if (placed.Count == moving.Count || !IsFreeform(kind)) return placed;
        // A crowded shape wastes the space between cells. Snapping it to the grid makes room for everyone.
        var snapped = field.Settle(moving, wanted.Select(grid.Snap).ToList(), pinned);
        return snapped.Count > placed.Count ? snapped : placed;
    }

    /// <summary>Arranges by the user's own layout. Icons that no area asks for stay where they are.</summary>
    public static IReadOnlyDictionary<string, Spot> Arrange(Preset preset, IEnumerable<DesktopIcon> icons, IReadOnlyList<Grid> screens)
    {
        var (moving, pinned) = Sort(icons); var (areas, lots, staying) = Share(preset, moving, screens); pinned.AddRange(staying.Select(i => new Spot(i.X, i.Y))); var order = new List<DesktopIcon>(); var wanted = new List<Spot>();
        for (var n = 0; n < areas.Count; n++) { var lot = InOrder(lots[n]); if (lot.Count == 0) continue; order.AddRange(lot); wanted.AddRange(Inside(lot, areas[n], screens[areas[n].Screen])); }
        return new Field(screens).Settle(order, wanted, pinned);
    }

    /// <summary>How many icons each area of a layout gets, and how many have no area and stay where they are.</summary>
    public static (IReadOnlyList<int> Each, int Staying) Count(Preset preset, IEnumerable<DesktopIcon> icons, IReadOnlyList<Grid> screens)
    {
        var (areas, lots, staying) = Share(preset, Sort(icons).Item1, screens); return (preset.Areas.Select(a => areas.FindIndex(x => ReferenceEquals(x, a)) is >= 0 and var n ? lots[n].Count : 0).ToList(), staying.Count);
    }

    static (List<PresetArea> Areas, List<List<DesktopIcon>> Lots, List<DesktopIcon> Staying) Share(Preset preset, List<DesktopIcon> moving, IReadOnlyList<Grid> screens)
    {
        var areas = preset.Areas.Where(a => a.Screen >= 0 && a.Screen < screens.Count).ToList(); var named = areas.SelectMany(a => a.Groups).ToHashSet(); var staying = new List<DesktopIcon>();
        var lots = areas.Select(_ => new List<DesktopIcon>()).ToList();
        // Groups that the same areas ask for are shared out between those areas together.
        foreach (var batch in moving.GroupBy(i => string.Join(',', areas.Select((a, n) => (a, n)).Where(x => named.Contains(i.Group) ? x.a.Groups.Contains(i.Group) : x.a.Groups.Count == 0).Select(x => x.n))))
        {
            if (batch.Key.Length == 0) { staying.AddRange(batch); continue; }
            var mine = batch.Key.Split(',').Select(int.Parse).ToList();
            var parts = Split(batch.ToList(), mine.Select(n => { var c = areas[n].Cells(screens[areas[n].Screen]); return (double)c.Columns * c.Rows; }).ToList());
            for (var k = 0; k < mine.Count; k++) lots[mine[k]].AddRange(parts[k]);
        }
        return (areas, lots, staying);
    }

    static List<DesktopIcon> InOrder(IEnumerable<DesktopIcon> icons) => icons.OrderBy(i => i.Rank).ThenBy(i => i.Group, StringComparer.Ordinal).ThenBy(i => i.Name, StringComparer.OrdinalIgnoreCase).ThenBy(i => i.Id, StringComparer.Ordinal).ToList();
    static (List<DesktopIcon> Moving, List<Spot> Pinned) Sort(IEnumerable<DesktopIcon> icons) { var all = icons.ToList(); return (InOrder(all.Where(i => !i.Pinned)), all.Where(i => i.Pinned).Select(i => new Spot(i.X, i.Y)).ToList()); }

    // ---- who goes to which monitor ----
    enum Role { Work, Play, File, Tool }
    static Role RoleOf(Category c) => c switch
    {
        Category.Chat or Category.Media or Category.Games => Role.Play,
        Category.Folders or Category.Documents or Category.Pictures or Category.Recordings or Category.Projects or Category.Archives or Category.Files => Role.File,
        Category.Tools or Category.Other => Role.Tool,
        _ => Role.Work,
    };
    /// <summary>A group the user made goes where most of its icons belong, and is never torn apart.</summary>
    static Dictionary<string, Role> Roles(List<DesktopIcon> icons) => icons.GroupBy(i => i.Group).ToDictionary(g => g.Key, g => g.GroupBy(i => RoleOf(i.Category)).OrderByDescending(r => r.Count()).ThenBy(r => r.Key).First().Key);

    /// <summary>The monitor in front of the user: the middle one, or the main one when there is no middle.</summary>
    static int Centre(int count, int main) => count >= 3 ? (count - 1) / 2 + (count % 2 == 0 && main == count / 2 ? 1 : 0) : main;
    static int Beside(int count, int main) => count == 1 ? 0 : main + 1 < count ? main + 1 : main - 1;

    static List<Spot> ByRole(List<DesktopIcon> icons, IReadOnlyList<Grid> screens, Func<Role, int> screen)
    {
        var roles = Roles(icons); var spots = new Dictionary<string, Spot>();
        foreach (var lot in icons.GroupBy(i => screen(roles[i.Group]))) { var items = lot.ToList(); var at = Groups(items, screens[lot.Key]); for (var i = 0; i < items.Count; i++) spots[items[i].Id] = at[i]; }
        return icons.Select(i => spots[i.Id]).ToList();
    }

    /// <summary>Gives each monitor its share of whole groups and lays them out there.</summary>
    static List<Spot> Share(List<DesktopIcon> icons, IReadOnlyList<Grid> screens, Func<List<DesktopIcon>, Grid, List<Spot>> layout) =>
        Split(icons, screens.Select(g => (double)g.Capacity).ToList()).SelectMany((part, n) => part.Count == 0 ? [] : layout(part, screens[n])).ToList();

    /// <summary>
    /// Cuts an ordered list into parts sized like the weights. Cutting between two groups is free, cutting
    /// through one costs, so groups stay whole unless that would leave the parts badly uneven.
    /// </summary>
    internal static List<List<DesktopIcon>> Split(List<DesktopIcon> icons, IReadOnlyList<double> weights)
    {
        int n = icons.Count, parts = weights.Count; var total = weights.Sum(); if (parts == 1) return [icons];
        var cost = new double[parts + 1, n + 1]; var from = new int[parts + 1, n + 1];
        for (var p = 0; p <= parts; p++) for (var i = 0; i <= n; i++) cost[p, i] = p == 0 && i == 0 ? 0 : double.MaxValue;
        for (var p = 1; p <= parts; p++)
        {
            var ideal = Math.Max(.5, n * weights[p - 1] / total);
            for (var i = 0; i <= n; i++) for (var j = 0; j <= i; j++)
            {
                if (cost[p - 1, j] == double.MaxValue) continue;
                var size = i - j; var c = cost[p - 1, j] + (size - ideal) * (size - ideal) / ideal + (j > 0 && j < n && icons[j].Group == icons[j - 1].Group ? n * .12 : 0) + (size > weights[p - 1] ? (size - weights[p - 1]) * n : 0);
                if (c < cost[p, i]) { cost[p, i] = c; from[p, i] = j; }
            }
        }
        var result = new List<List<DesktopIcon>>(); for (int p = parts, end = n; p > 0; p--) { var start = from[p, end]; result.Insert(0, icons.GetRange(start, end - start)); end = start; }
        return result;
    }

    // ---- along the edges ----

    /// <summary>A column on the far left, a dock along the top, a column on the far right. Over two monitors the dock straddles the gap.</summary>
    static List<Spot> ThreeSides(List<DesktopIcon> icons, Field f)
    {
        int left = f.Screens[0].Rows, right = f.Screens[^1].Rows; var parts = Split(icons, [left * 8, (left + right) * 6.5, right * 8]);      // the dock carries a little more than a side
        return [.. Edge(f.Screens[0], parts[0].Count, false), .. Across(f, parts[1].Count, 2, false), .. Edge(f.Screens[^1], parts[2].Count, true)];
    }

    /// <summary>Columns on the two outer edges of the desktop, or on the two inner edges that face the middle.</summary>
    static List<Spot> Sides(List<DesktopIcon> icons, Field f, bool inner)
    {
        var parts = Split(icons, [f.Screens[0].Rows * 99, f.Screens[^1].Rows * 99]); return [.. Edge(f.Screens[0], parts[0].Count, inner), .. Edge(f.Screens[^1], parts[1].Count, !inner)];
    }

    /// <summary>Full-height columns against one side, vertically centred.</summary>
    static List<Spot> Edge(Grid g, int count, bool right)
    {
        var spots = new List<Spot>(); if (count == 0) return spots; var columns = Math.Min(g.Columns, (count + g.Rows - 1) / g.Rows);
        for (int c = 0, left = count; c < columns; c++)
        {
            var here = Math.Min(g.Rows, (left + columns - c - 1) / (columns - c)); left -= here;
            for (var r = 0; r < here; r++) spots.Add(g.At(right ? g.Columns - 1 - c : c, (g.Rows - here) / 2 + r));
        }
        while (spots.Count < count) spots.Add(spots[^1]);
        return spots;
    }

    /// <summary>Rows along the top or bottom that run over every monitor, centred on the middle of the desk.</summary>
    static List<Spot> Across(Field f, int count, int keepClear, bool bottom)
    {
        var spots = new List<Spot>(); if (count == 0) return spots; var middle = f.Middle;
        var most = Math.Max(1, (int)(2 * Math.Min(middle, f.Columns - middle)) - 2 * keepClear); var rows = Math.Min(f.Screens.Min(g => g.Rows), (count + most - 1) / most);
        for (int r = 0, left = count; r < rows; r++)
        {
            var here = Math.Min(most, (left + rows - r - 1) / (rows - r)); left -= here; var start = (int)Math.Floor(middle - here / 2.0);
            for (var c = 0; c < here; c++) spots.Add(f.At(Math.Clamp(start + c, 0, f.Columns - 1), r, bottom));
        }
        while (spots.Count < count) spots.Add(spots[^1]);
        return spots;
    }

    /// <summary>Spread evenly around the edge of everything, then around the next ring inwards.</summary>
    static List<Spot> Frame(List<DesktopIcon> icons, Field f)
    {
        var spots = new List<Spot>();
        for (var ring = 0; spots.Count < icons.Count; ring++)
        {
            var cells = Ring(f, ring); if (cells.Count == 0) break;
            var take = Math.Min(cells.Count, icons.Count - spots.Count);
            for (var i = 0; i < take; i++) spots.Add(cells[(int)((long)i * cells.Count / take)]);
        }
        while (spots.Count < icons.Count) spots.Add(f.At(0, 0, false));
        return spots;
    }

    static List<Spot> Ring(Field f, int inset)
    {
        int l = inset, r = f.Columns - 1 - inset; var cells = new List<Spot>(); int lowLeft = f.Screens[0].Rows - 1 - inset, lowRight = f.Screens[^1].Rows - 1 - inset, low = f.Screens.Min(g => g.Rows) - 1 - inset;
        if (l > r || inset > low) return cells;
        for (var c = l; c <= r; c++) cells.Add(f.At(c, inset, false));
        for (var y = inset + 1; y <= lowRight; y++) cells.Add(f.At(r, y, false));
        if (low > inset) for (var c = r - 1; c >= l; c--) cells.Add(f.At(c, inset, true));
        if (r > l) for (var y = lowLeft - 1; y > inset; y--) cells.Add(f.At(l, y, false));
        return cells;
    }

    // ---- on one monitor ----

    /// <summary>One row for each group. When there are more groups than rows, groups share a row with a gap between them.</summary>
    static List<Spot> GroupRows(List<DesktopIcon> icons, Grid g)
    {
        var groups = icons.GroupBy(i => i.Group).Select(x => x.Count()).ToList();
        if (groups.Sum(n => (n + g.Columns - 1) / g.Columns) <= g.Rows)
        {
            var spots = new List<Spot>(); var row = 0;
            foreach (var n in groups) { for (var i = 0; i < n; i++) spots.Add(g.At(i % g.Columns, row + i / g.Columns)); row += (n + g.Columns - 1) / g.Columns; }
            return spots;
        }
        foreach (var gap in new[] { 1, 0 })
        {
            var spots = new List<Spot>(); int column = 0, row = 0;
            foreach (var n in groups)
            {
                if (column > 0 && column + n > g.Columns) { column = 0; row++; }
                for (var i = 0; i < n; i++) { if (column == g.Columns) { column = 0; row++; } spots.Add(g.At(column++, row)); }
                column += gap; if (column >= g.Columns) { column = 0; row++; }
            }
            if (spots.All(g.Contains)) return spots;
        }
        return Columns(icons, g);
    }

    static List<Spot> Columns(List<DesktopIcon> icons, Grid g) => icons.Select((_, i) => g.At(i / g.Rows, i % g.Rows)).ToList();

    /// <summary>Each category is a compact block; blocks sit on shelves with an empty cell between them.</summary>
    static List<Spot> Groups(List<DesktopIcon> icons, Grid g)
    {
        var blocks = icons.GroupBy(i => i.Group).Select(x => x.ToList()).ToList();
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
        static int Corner(Role r) => r switch { Role.Play => 1, Role.File => 2, Role.Tool => 3, _ => 0 };
        var spots = new Dictionary<string, Spot>(); var roles = Roles(icons);
        foreach (var zone in icons.GroupBy(i => Corner(roles[i.Group])))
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

    // ---- inside an area the user drew ----
    static List<Spot> Inside(List<DesktopIcon> icons, PresetArea area, Grid g)
    {
        var (column, row, columns, rows) = area.Cells(g); var flat = columns >= rows; int length = flat ? columns : rows, depth = flat ? rows : columns, n = icons.Count;
        // Lines hug the edge of the monitor the area touches. Anywhere else they start at the top or left, or sit in the middle.
        var far = flat ? row > 0 && row + rows == g.Rows : column > 0 && column + columns == g.Columns; var near = flat ? row == 0 : column == 0;
        Spot At(int along, int line) => flat ? g.At(column + along, row + (far ? depth - 1 - line : line)) : g.At(column + (far ? depth - 1 - line : line), row + along);

        var sizes = area.Fill == Fill.Lines ? icons.GroupBy(i => i.Group).SelectMany(x => Enumerable.Range(0, (x.Count() + length - 1) / length).Select(k => Math.Min(length, x.Count() - k * length))).ToList() : [];
        if (sizes.Count == 0 || sizes.Count > depth)
        {
            var lines = Math.Clamp((n + length - 1) / length, 1, depth); sizes = []; var left = n;
            for (var l = 0; l < lines; l++) { var here = area.Fill is Fill.Centre or Fill.Spread ? (left + lines - l - 1) / (lines - l) : Math.Min(left, length); here = Math.Min(here, length); sizes.Add(here); left -= here; }
        }
        var first = area.Fill == Fill.Centre && !far && !near ? (depth - sizes.Count) / 2 : 0; var spots = new List<Spot>();
        for (var l = 0; l < sizes.Count; l++)
            for (var i = 0; i < sizes[l]; i++)
                spots.Add(At(area.Fill switch { Fill.Centre => (length - sizes[l]) / 2 + i, Fill.Spread => sizes[l] == 1 ? length / 2 : (int)Math.Round(i * (length - 1.0) / (sizes[l] - 1)), _ => i }, first + l));
        while (spots.Count < n) spots.Add(At(length - 1, depth - 1));                                  // too many for the area: the nearest free cells take them
        return spots;
    }
}

/// <summary>Several monitors seen as one wide desktop. Columns are numbered across all of them, from left to right.</summary>
sealed class Field(IReadOnlyList<Grid> screens)
{
    public IReadOnlyList<Grid> Screens => screens;
    public int Columns { get; } = screens.Sum(g => g.Columns);

    /// <summary>The middle of the desk, counted in columns: the gap between two monitors, or the centre of the middle one.</summary>
    public double Middle => screens.Take(screens.Count / 2).Sum(g => g.Columns) + (screens.Count % 2 == 1 ? screens[screens.Count / 2].Columns / 2.0 : 0);

    public Spot At(int column, int row, bool fromBottom)
    {
        var s = 0; while (column >= screens[s].Columns && s < screens.Count - 1) column -= screens[s++].Columns;
        var g = screens[s]; row = Math.Clamp(row, 0, g.Rows - 1); return g.At(column, fromBottom ? g.Rows - 1 - row : row);
    }

    /// <summary>Gives every icon its wanted spot, or the nearest free grid cell when that spot is taken.</summary>
    public Dictionary<string, Spot> Settle(List<DesktopIcon> icons, List<Spot> wanted, List<Spot> pinned)
    {
        var g = screens[0]; var taken = new List<Spot>(pinned); var result = new Dictionary<string, Spot>(); var homeless = new List<(DesktopIcon Icon, Spot Wanted)>();
        for (var i = 0; i < icons.Count; i++)
        {
            if (screens.Any(s => s.Contains(wanted[i])) && !taken.Any(t => g.Overlap(t, wanted[i]))) { taken.Add(wanted[i]); result[icons[i].Id] = wanted[i]; }
            else homeless.Add((icons[i], wanted[i]));
        }
        if (homeless.Count == 0) return result;
        var cells = screens.SelectMany(s => Enumerable.Range(0, s.Columns).SelectMany(c => Enumerable.Range(0, s.Rows).Select(r => s.At(c, r)))).ToList();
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
