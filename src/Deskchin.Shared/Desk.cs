using Deskchin.Core;
using Deskchin.Render;
namespace Deskchin.Shared;

/// <summary>What happened, in numbers the interface turns into words.</summary>
public sealed record Outcome(int Moved, int Stuck, ChangeResult? Look);

/// <summary>The user's desktop and everything Deskchin can do to it. Reading is free; only Arrange and PutBack change anything.</summary>
public sealed class Desk(Settings settings, IDesktop desktop)
{
    readonly Dictionary<string, (Picture Image, Symbol Symbol)> _art = [];
    readonly History _history = new(Path.Combine(Settings.Folder, "history"));
    readonly IIconChanger _changer = desktop.Icons;
    List<Backdrop> _backdrops = []; string _stamp = "";

    public DesktopState State { get; private set; } = null!;
    /// <summary>The wallpaper of each connected monitor.</summary>
    public IReadOnlyList<Picture> Walls { get; private set; } = [];
    /// <summary>A very small copy. Stretched over the window it becomes the soft colour behind the glass.</summary>
    public Picture WallGlow { get; private set; } = null!;
    public PresetStore Own { get; } = new(Settings.Folder);
    public Grouping Groups => settings.Groups;
    public bool CanPutBack => _history.Any;
    public bool HasLook => _changer.Any;
    public bool LookIsStale => _changer.Any && settings.DrawnOver != _stamp;

    public void Refresh() => Read()();

    /// <summary>
    /// The slow half of a refresh, which may run on any thread. The action it returns puts the result in place and says
    /// whether anything is different. Run that where the rest of the app uses this object.
    /// </summary>
    public Func<bool> Read()
    {
        var state = desktop.Read(); var walls = state.Screens.Select(desktop.Wallpaper).ToList(); var stamp = string.Join(" + ", walls.Select(w => w.Stamp)) + " @ " + state.IconSize;
        var backdrops = stamp != _stamp || _backdrops.Count == 0 ? walls.Select(w => new Backdrop(w.Picture, state.IconSize)).ToList() : null; var glow = backdrops is null ? null : walls[state.MainScreen].Picture.Resize(32, 18);
        var known = _art; var art = new Dictionary<string, (Picture, Symbol)>();
        foreach (var i in state.Icons) if (!known.ContainsKey(i.Id) && _changer.Original(i.Path) is { } p) art[i.Id] = (_changer.IsChanged(i.Path) ? p : desktop.Artwork(i.Path, state.IconSize) ?? p, Symbol.From(p));
        return () =>
        {
            var old = State; State = state; Sort(); foreach (var (id, a) in art) _art[id] = a;
            if (backdrops is not null) { _stamp = stamp; _backdrops = backdrops; Walls = walls.Select(w => w.Picture).ToList(); WallGlow = glow!; }
            return old is null || backdrops is not null || !old.Icons.SequenceEqual(State.Icons) || !old.Screens.SequenceEqual(State.Screens) || old.Flags != State.Flags;
        };
    }

    /// <summary>Applies the user's pins and groups to what was read.</summary>
    void Sort() => State = State with { Icons = Groups.Apply(State.Icons.Select(i => i with { Pinned = settings.Pinned.Contains(i.Id), Category = Classifier.Classify(i) })) };

    /// <summary>Where every icon is today.</summary>
    public static Dictionary<string, Spot> Places(IEnumerable<DesktopIcon> icons) => icons.ToDictionary(i => i.Id, i => new Spot(i.X, i.Y));

    /// <summary>Where every icon on these monitors would end up.</summary>
    public IReadOnlyDictionary<string, Spot> Plan(Choice choice, Stage stage)
    {
        var all = Places(stage.Icons); if (choice.Keeps) return all;
        foreach (var (id, s) in choice.Own is { } own ? Layouts.Arrange(own, stage.Icons, stage.Grids) : Layouts.Arrange(choice.Kind!.Value, stage.Icons, stage.Grids, stage.Main, State.FixedGrid)) all[id] = s;
        return all;
    }

    public Picture? Image(string id) => _art.TryGetValue(id, out var a) ? a.Image : null;
    public Picture? Image(DesktopIcon icon, Spot at, IconLook look, int size, Stage stage)
    {
        if (!_changer.CanChange(icon) || !_art.TryGetValue(icon.Id, out var a)) return Image(icon.Id);
        var n = stage.ScreenOf(at); var b = stage.Screens[n].Bounds; return Glass.Tile(a.Symbol, size, look, _backdrops[stage.Source[n]], at.X - b.Left, at.Y - b.Top, State.IconSize);
    }

    public (int Change, int Leave, int Admin) LookCounts()
    {
        var can = State.Icons.Where(_changer.CanChange).ToList(); return (can.Count, State.Icons.Count - can.Count, can.Count(_changer.NeedsAdmin));
    }
    public bool LookShowsElsewhere => _changer.ShowsElsewhere(State);

    public void Pin(string id) { if (!settings.Pinned.Remove(id)) settings.Pinned.Add(id); settings.Save(); Sort(); }

    /// <summary>Puts one icon in a group. Null hands it back to Deskchin's own judgement.</summary>
    public void Regroup(string id, string? group) { if (group is null) Groups.Icons.Remove(id); else Groups.Icons[id] = group; GroupsChanged(); }
    /// <summary>Puts every file of a type in a group, now and later. Null drops the rule.</summary>
    public void RegroupType(string type, string? group)
    {
        if (group is null) Groups.Types.Remove(type); else { Groups.Types[type] = group; foreach (var i in State.Icons.Where(i => Classifier.FileType(i) == type)) Groups.Icons.Remove(i.Id); }
        GroupsChanged();
    }
    public void GroupsChanged() { settings.Save(); Sort(); }
    public string NameOf(string group) => Groups.Own.Find(g => g.Id == group)?.Name ?? (Enum.TryParse<Category>(group, out var c) ? Text.Of(c) : group);

    /// <param name="look">The look the desktop should have afterwards. Null means the icons' own look.</param>
    public async Task<Outcome> Arrange(Choice choice, int screens, IconLook? look)
    {
        Refresh(); var stage = Stage.Of(State, screens); if (!stage.Real) throw new InvalidOperationException("not enough monitors");
        var plan = Plan(choice, stage); var now = Places(stage.Icons); var moves = plan.Where(p => now[p.Key] != p.Value).ToDictionary(p => p.Key, p => p.Value);
        var snapshot = new Snapshot(DateTime.UtcNow, State.Flags, Places(State.Icons)); _history.Push(snapshot);
        IReadOnlyList<string> stuck = [];
        if (!choice.Keeps)
        {
            bool? snap = State.FixedGrid ? null : choice.Freeform ? false : settings.TurnedSnapOff ? true : null;
            if (snap is { } s) { settings.TurnedSnapOff = !s && (State.SnapToGrid || settings.TurnedSnapOff); settings.Save(); }
            try { stuck = desktop.Move(plan.Where(p => !IsPinned(p.Key)).ToDictionary(p => p.Key, p => p.Value), snap); }
            catch { Try(() => desktop.Restore(snapshot)); throw; }
        }
        var had = _changer.Any; ChangeResult? changed = null;
        if (look is { } l) changed = await Draw(l);
        else if (had) { changed = await desktop.Run(_changer.Restore); Drew(null); }
        if (_changer.Any != had) _history.ReplaceLast(snapshot with { LooksChanged = true });
        Refresh(); return new(moves.Count - stuck.Count(moves.ContainsKey), stuck.Count, changed);
    }

    bool IsPinned(string id) => settings.Pinned.Contains(id);

    /// <summary>Draws the icons for the positions and wallpaper they have right now.</summary>
    public async Task<ChangeResult> Draw(IconLook look)
    {
        Refresh(); var state = State; var size = State.IconSize; var backs = _backdrops;
        var result = await desktop.Run(() => _changer.Apply(state, (icon, art) =>
        {
            var symbol = Symbol.From(art); var on = state.ScreenOf(icon.X, icon.Y); var b = state.Screens[on].Bounds; return n => Glass.Tile(symbol, n, look, backs[on], icon.X - b.Left, icon.Y - b.Top, size);
        }));
        Drew(_changer.Any ? look : null); return result;
    }
    void Drew(IconLook? look) { settings.DrawnLook = look; settings.DrawnOver = look is null ? null : _stamp; settings.Save(); }

    /// <summary>Undoes the last Arrange: positions, desktop settings, and the icons' look if that run changed it.</summary>
    public async Task<Outcome> PutBack()
    {
        if (_history.Peek() is not { } s) return new(0, 0, null);
        var screens = desktop.Read().Screens; var reachable = s.Spots.Where(p => screens.Any(x => x.Bounds.Contains(p.Value.X, p.Value.Y))).ToDictionary(p => p.Key, p => p.Value);      // a monitor may have been unplugged since
        var lost = desktop.Restore(s with { Spots = reachable }); if ((s.ViewFlags & DesktopState.SnapFlag) != 0 && settings.TurnedSnapOff) { settings.TurnedSnapOff = false; settings.Save(); }
        ChangeResult? look = null;
        if (s.LooksChanged && _changer.Any) { look = await desktop.Run(_changer.Restore); if (!_changer.Any) Drew(null); }
        else if (_changer.Any && settings.DrawnLook is { } l) look = await Draw(l);
        if (look is null or { Refused: 0 }) _history.Drop();
        Refresh(); return new(reachable.Count - lost.Count, s.Spots.Count - reachable.Count + lost.Count, look);
    }

    static void Try(Action act) { try { act(); } catch (Exception e) when (e is System.Runtime.InteropServices.COMException or InvalidOperationException or DesktopException) { } }
}
