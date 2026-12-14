using System.Windows.Media;
using System.Windows.Media.Imaging;
using Deskchin.Core;
using Deskchin.Render;
using Deskchin.Shell;
namespace Deskchin.App;

/// <summary>What happened, in numbers the interface turns into words.</summary>
sealed record Outcome(int Moved, int Stuck, ChangeResult? Look);

/// <summary>The user's desktop and everything Deskchin can do to it. Reading is free; only Arrange and PutBack change anything.</summary>
sealed class Desk(Settings settings)
{
    readonly Dictionary<string, (BitmapSource Image, Symbol Symbol)> _art = [];
    readonly History _history = new(System.IO.Path.Combine(Settings.Folder, "history"));
    IconChanger _changer = new(Settings.Folder);
    Backdrop? _backdrop; string _stamp = "";

    public DesktopState State { get; private set; } = null!;
    public BitmapSource Wall { get; private set; } = null!;
    /// <summary>A very small copy. Stretched over the window it becomes the soft colour behind the glass.</summary>
    public BitmapSource WallGlow { get; private set; } = null!;
    public bool CanPutBack => _history.Any;
    public bool HasLook => _changer.Any;
    public bool LookIsStale => _changer.Any && settings.DrawnOver != _stamp;

    public void Refresh()
    {
        var state = DesktopView.Read();
        State = state with { Icons = state.Icons.Select(i => i with { Pinned = settings.Pinned.Contains(i.Id), Category = settings.Corrections.GetValueOrDefault(i.Id, i.Category) }).ToList() };
        var (wall, stamp) = Wallpaper.Read(State.Screen);
        if (stamp != _stamp || _backdrop is null)
        {
            _stamp = stamp; _backdrop = new Backdrop(wall, State.IconSize); Wall = Bitmap(wall);
            var small = new TransformedBitmap(Wall, new ScaleTransform(32.0 / wall.Width, 18.0 / wall.Height)); small.Freeze(); WallGlow = small;
        }
        foreach (var i in State.Icons)
            if (!_art.ContainsKey(i.Id) && _changer.Original(i.Path) is { } p) _art[i.Id] = (Bitmap(_changer.IsChanged(i.Path) ? p : DesktopView.Artwork(i.Path, State.IconSize) ?? p), Symbol.From(p));
    }

    static BitmapSource Bitmap(Picture p) { var b = BitmapSource.Create(p.Width, p.Height, 96, 96, PixelFormats.Bgra32, null, p.Bgra, p.Width * 4); b.Freeze(); return b; }

    public IReadOnlyDictionary<string, Spot> Current => State.Icons.ToDictionary(i => i.Id, i => new Spot(i.X, i.Y));

    /// <summary>Where every icon would end up. Null keeps today's layout.</summary>
    public IReadOnlyDictionary<string, Spot> Plan(LayoutKind? kind)
    {
        var all = new Dictionary<string, Spot>(Current); if (kind is { } k) foreach (var (id, s) in Layouts.Arrange(k, State.Icons, State.Grid)) all[id] = s;
        return all;
    }

    public ImageSource? Image(string id) => _art.TryGetValue(id, out var a) ? a.Image : null;
    public ImageSource? Image(DesktopIcon icon, Spot at, IconLook look, int size) =>
        IconChanger.CanChange(icon) && _art.TryGetValue(icon.Id, out var a) ? Bitmap(Glass.Tile(a.Symbol, size, look, _backdrop!, at.X - State.Screen.Left, at.Y - State.Screen.Top, State.IconSize)) : Image(icon.Id);

    public (int Change, int Leave, int Admin) LookCounts()
    {
        var can = State.Icons.Where(IconChanger.CanChange).ToList(); return (can.Count, State.Icons.Count - can.Count, can.Count(_changer.NeedsAdmin));
    }

    public void Pin(string id) { if (!settings.Pinned.Remove(id)) settings.Pinned.Add(id); settings.Save(); Mark(id, i => i with { Pinned = settings.Pinned.Contains(id) }); }
    public void Correct(string id, Category c) { settings.Corrections[id] = c; settings.Save(); Mark(id, i => i with { Category = c }); }
    void Mark(string id, Func<DesktopIcon, DesktopIcon> change) => State = State with { Icons = State.Icons.Select(i => i.Id == id ? change(i) : i).ToList() };

    /// <param name="look">The look the desktop should have afterwards. Null means the icons' own look.</param>
    public async Task<Outcome> Arrange(LayoutKind? kind, IconLook? look)
    {
        Refresh(); var plan = Plan(kind); var now = Current; var moves = plan.Where(p => now[p.Key] != p.Value).ToDictionary(p => p.Key, p => p.Value);
        var snapshot = new Snapshot(DateTime.UtcNow, State.Flags, new(now)); _history.Push(snapshot);
        IReadOnlyList<string> stuck = [];
        if (kind is { } k)
        {
            bool? snap = Layouts.IsFreeform(k) ? false : settings.TurnedSnapOff ? true : null;
            if (snap is { } s) { settings.TurnedSnapOff = !s && (State.SnapToGrid || settings.TurnedSnapOff); settings.Save(); }
            try { stuck = DesktopView.Move(plan.Where(p => !IsPinned(p.Key)).ToDictionary(p => p.Key, p => p.Value), snap); }
            catch { Try(() => DesktopView.Restore(snapshot)); throw; }
        }
        var had = _changer.Any; ChangeResult? changed = null;
        if (look is { } l) changed = await Draw(l);
        else if (had) { changed = await OnSta(() => _changer.Restore(IconChanger.AskWindows)); Drew(null); }
        if (_changer.Any != had) _history.ReplaceLast(snapshot with { LooksChanged = true });
        Refresh(); return new(moves.Count - stuck.Count(moves.ContainsKey), stuck.Count, changed);
    }

    bool IsPinned(string id) => settings.Pinned.Contains(id);

    /// <summary>Draws the icons for the positions and wallpaper they have right now.</summary>
    public async Task<ChangeResult> Draw(IconLook look)
    {
        Refresh(); var icons = State.Icons; var screen = State.Screen; var size = State.IconSize; var back = _backdrop!;
        var sizes = new[] { 16, 20, 24, 32, 40, 48, 64, 96, 128, 256, size }.Distinct().Where(s => s <= 256).ToArray();
        var result = await OnSta(() => _changer.Apply(icons, (icon, art) =>
        {
            var symbol = Symbol.From(art); return IcoFile.Write(sizes.Select(n => Glass.Tile(symbol, n, look, back, icon.X - screen.Left, icon.Y - screen.Top, size)));
        }, IconChanger.AskWindows));
        Drew(_changer.Any ? look : null); return result;
    }
    void Drew(IconLook? look) { settings.DrawnLook = look; settings.DrawnOver = look is null ? null : _stamp; settings.Save(); }

    /// <summary>Undoes the last Arrange: positions, desktop settings, and the icons' look if that run changed it.</summary>
    public async Task<Outcome> PutBack()
    {
        if (_history.Peek() is not { } s) return new(0, 0, null);
        var lost = DesktopView.Restore(s); if ((s.ViewFlags & 4) != 0 && settings.TurnedSnapOff) { settings.TurnedSnapOff = false; settings.Save(); }
        ChangeResult? look = null;
        if (s.LooksChanged && _changer.Any) { look = await OnSta(() => _changer.Restore(IconChanger.AskWindows)); if (!_changer.Any) Drew(null); }
        else if (_changer.Any && settings.DrawnLook is { } l) look = await Draw(l);
        if (look is null or { Refused: 0 }) _history.Drop();
        Refresh(); return new(s.Spots.Count - lost.Count, lost.Count, look);
    }

    static void Try(Action act) { try { act(); } catch (Exception e) when (e is System.Runtime.InteropServices.COMException or InvalidOperationException) { } }

    /// <summary>Windows' shell objects need a single-threaded apartment, and drawing should not freeze the window.</summary>
    static Task<T> OnSta<T>(Func<T> work)
    {
        var done = new TaskCompletionSource<T>(); var t = new Thread(() => { try { done.SetResult(work()); } catch (Exception e) { done.SetException(e); } }) { IsBackground = false };
        t.SetApartmentState(ApartmentState.STA); t.Start(); return done.Task;
    }
}
