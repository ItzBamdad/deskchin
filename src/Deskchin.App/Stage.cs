using Deskchin.Core;
using Deskchin.Shell;
namespace Deskchin.App;

/// <summary>What to arrange by: a ready-made layout, one of the user's own, or neither, which keeps today's places.</summary>
readonly record struct Choice(LayoutKind? Kind, Preset? Own)
{
    public bool Keeps => Kind is null && Own is null;
    public bool Freeform => Kind is { } k && Layouts.IsFreeform(k);
}

/// <summary>The monitors a layout works with, and the icons on them.</summary>
/// <param name="Source">For each of them, the connected monitor it is, or the one it imitates.</param>
/// <param name="Real">False when there are fewer monitors connected, so this is only for looking.</param>
sealed record Stage(IReadOnlyList<Screen> Screens, IReadOnlyList<int> Source, int Main, IReadOnlyList<DesktopIcon> Icons, bool Real)
{
    public IReadOnlyList<Grid> Grids { get; } = Screens.Select(s => s.Grid).ToList();
    public Area Bounds { get; } = Around(Screens);

    static Area Around(IReadOnlyList<Screen> all)
    {
        int l = all.Min(s => s.Bounds.Left), t = all.Min(s => s.Bounds.Top); return new(l, t, all.Max(s => s.Bounds.Left + s.Bounds.Width) - l, all.Max(s => s.Bounds.Top + s.Bounds.Height) - t);
    }

    public int ScreenOf(Spot s) { for (var i = 0; i < Screens.Count; i++) if (Screens[i].Bounds.Contains(s.X, s.Y)) return i; return Main; }

    public static Stage Of(DesktopState state, int count)
    {
        var all = state.Screens; var main = state.MainScreen;
        if (count == all.Count) return new(all, Enumerable.Range(0, count).ToList(), main, state.Icons, true);
        if (count < all.Count)
        {
            var pick = new List<int> { main }; for (var step = 1; pick.Count < count; step++) { if (main + step < all.Count) pick.Add(main + step); if (pick.Count < count && main - step >= 0) pick.Add(main - step); }       // the main one and its nearest neighbours
            pick.Sort(); return new(pick.Select(i => all[i]).ToList(), pick, pick.IndexOf(main), state.Icons.Where(i => pick.Contains(state.ScreenOf(i.X, i.Y))).ToList(), true);
        }
        // Not enough monitors: imagine copies of the main one, first on the right, then on the left.
        var screens = all.ToList(); var real = main; var source = Enumerable.Range(0, all.Count).ToList();
        while (screens.Count < count)
        {
            var right = screens.Count % 2 == 1; var edge = right ? screens[^1] : screens[0]; var m = all[main];
            var left = right ? edge.Bounds.Left + edge.Bounds.Width : edge.Bounds.Left - m.Bounds.Width; var shift = left - m.Bounds.Left;
            var copy = new Screen(m.Grid with { Left = m.Grid.Left + shift }, m.Bounds with { Left = left }, m.Corner, false);
            if (right) { screens.Add(copy); source.Add(real); } else { screens.Insert(0, copy); source.Insert(0, real); }
        }
        return new(screens, source, screens.FindIndex(s => s.Main), state.Icons, false);
    }
}
