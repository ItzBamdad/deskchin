using System.Globalization;
using System.Text.RegularExpressions;
using Deskchin.Core;
using Deskchin.Render;
using Deskchin.Shared;
namespace Deskchin.Platforms.Linux;

/// <summary>
/// Ubuntu's desktop, which GNOME shows through the Desktop Icons NG extension. Every icon's place is a note that
/// GIO keeps about the file. The extension reads the notes again when something on the Desktop changes.
/// </summary>
public sealed partial class GnomeDesktop : IDesktop, IIconSlot
{
    const string Ding = "org.gnome.shell.extensions.ding", Place = "nautilus-icon-position", NewPlace = "nautilus-icon-position2", Custom = "custom-icon", Trusted = "trusted";
    const uint KeepArranged = 1 << 8, KeepStacked = 1 << 9;
    const string Trash = "trash:///";
    static readonly string Home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
    readonly DesktopFolder _folder; readonly FileIconChanger _icons;

    public GnomeDesktop(string dataFolder) { _folder = new(DesktopFolder.Default, () => Setting("org.gnome.desktop.interface", "icon-theme") ?? "Yaru"); _icons = new(dataFolder, this); }

    public IIconChanger Icons => _icons;
    public Task<T> Run<T>(Func<T> work) => Task.Run(work);

    static string? Setting(string schema, string key) => Command.Run("gsettings", ["get", schema, key]) is { Ok: true } r ? Unquote(r.Out.Trim()) : null;
    static void Set(string schema, string key, string value) => Command.Run("gsettings", ["set", schema, key, value]);
    internal static string Unquote(string s) => s.Length > 1 && s[0] is '\'' or '"' && s[^1] == s[0] ? s[1..^1].Replace(@"\'", "'").Replace("\\\"", "\"").Replace(@"\\", @"\") : s;

    /// <summary>One monitor as the extension sees it: what the bars leave of it, and the cells in there.</summary>
    internal sealed record Monitor(Area Bounds, Area Work, double Zoom, bool Main)
    {
        /// <summary>What the dock covers of the extension's own area, at its left and right. Nothing, unless the extension has the sides mixed up.</summary>
        public (int Left, int Right) Covered { get; init; }
        /// <summary>The extension's own numbers for each icon size: the picture, and the smallest cell around it.</summary>
        public static (int Icon, int Width, int Height) Sizes(string? name) => name switch { "tiny" => (36, 70, 80), "small" => (48, 90, 90), "large" => (96, 130, 138), _ => (64, 120, 106) };

        (int Columns, int Rows, int Width, int Height) Count(string? size)
        {
            var (_, w, h) = Sizes(size); int width = (int)(Work.Width / Zoom), height = (int)(Work.Height / Zoom); return (Math.Max(1, width / (w + 8)), Math.Max(1, height / (h + 8)), width, height);
        }
        /// <summary>Columns that the dock hides, or a part of them. No icon goes there.</summary>
        (int First, int Left) Open(string? size) { var (columns, _, width, _) = Count(size); var cell = width * Zoom / columns; var first = (int)Math.Ceiling(Covered.Left / cell); return (first, Math.Max(1, columns - first - (int)Math.Ceiling(Covered.Right / cell))); }
        public Screen Screen(string? size)
        {
            var icon = Sizes(size).Icon; var (columns, rows, width, height) = Count(size); int cw = (int)(width / columns * Zoom), ch = (int)(height / rows * Zoom);
            var (first, open) = Open(size); return new(new(Work.Left + first * cw, Work.Top, open * cw, rows * ch, cw, ch, (cw - (int)(icon * Zoom)) / 2, (int)(6 * Zoom)), Bounds, new(Bounds.Left, Bounds.Top), Main);
        }
        /// <summary>The position to save for a cell. Two pixels inside it, like the extension does.</summary>
        public Spot Corner(int column, int row, string? size)
        {
            var (columns, rows, width, height) = Count(size); column += Open(size).First; return new(Work.Left + (int)((width * column / columns + 2) * Zoom), Work.Top + (int)((height * row / rows + 2) * Zoom));
        }
        public (int Column, int Row) CellAt(Spot s, string? size)
        {
            var (columns, rows, width, height) = Count(size); var (first, open) = Open(size); return (Math.Clamp((int)((s.X - Work.Left) / Zoom) / (width / columns) - first, 0, open - 1), Math.Clamp((int)((s.Y - Work.Top) / Zoom) / (height / rows), 0, rows - 1));
        }
    }

    [GeneratedRegex(@"'(\w+)': <?(-?[\d.]+(?:e[+-]?\d+)?)")] private static partial Regex Pair();

    /// <summary>Reads the monitors from what the extension tells its own desktop program.</summary>
    /// <param name="swapped">Older versions of the extension leave the room for the dock on the wrong side when the language is read from the right.</param>
    internal static List<Monitor> Monitors(string answer, bool swapped = false)
    {
        var all = new List<Dictionary<string, double>>();
        foreach (Match m in Pair().Matches(answer)) { if (all.Count == 0 || all[^1].ContainsKey(m.Groups[1].Value)) all.Add([]); all[^1][m.Groups[1].Value] = double.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture); }
        return all.Where(a => a.ContainsKey("width") && a.ContainsKey("height")).Select(a =>
        {
            int V(string key) => (int)a.GetValueOrDefault(key); int before = V(swapped ? "marginRight" : "marginLeft"), after = V(swapped ? "marginLeft" : "marginRight"); var bounds = new Area(V("x"), V("y"), V("width"), V("height"));
            var work = new Area(bounds.Left + before, bounds.Top + V("marginTop"), bounds.Width - before - after, bounds.Height - V("marginTop") - V("marginBottom"));
            var zoom = a.TryGetValue("scaleFactor", out var s) ? s : a.GetValueOrDefault("zoom", 1); return new Monitor(bounds, work, zoom < 1 ? 1 : zoom, V("monitorIndex") == V("primaryMonitor")) { Covered = swapped ? (after, before) : (0, 0) };
        }).OrderBy(m => m.Bounds.Left).ThenBy(m => m.Bounds.Top).ToList();
    }

    static bool? _swapped;
    static bool Swaps()
    {
        var code = new[] { Path.Combine(Home, ".local/share"), "/usr/local/share", "/usr/share" }.Select(f => f + "/gnome-shell/extensions/ding@rastersoft.com/app/desktopGrid.js").FirstOrDefault(File.Exists);
        try { if (code is null || File.ReadAllText(code).Contains("leftToRight", StringComparison.Ordinal)) return false; } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return false; }
        return Command.Run("gjs", ["-c", "imports.gi.versions.Gtk = '3.0'; const Gtk = imports.gi.Gtk; print(Gtk.get_locale_direction() === Gtk.TextDirection.RTL ? 'RTL' : 'LTR')"]).Out.Contains("RTL", StringComparison.Ordinal);      // the extension runs in gjs too
    }

    static List<Monitor> Monitors()
    {
        var r = Command.Run("gdbus", ["call", "--session", "--dest", "com.rastersoft.dingextension", "--object-path", "/com/rastersoft/dingextension/control", "--method", "org.gtk.Actions.Describe", "desktopGeometry"]);
        var all = r.Ok ? Monitors(r.Out, _swapped ??= Swaps()) : []; if (all.Count == 0) throw new DesktopException(Trouble.NoIcons, r.Error.Trim());
        return all.Any(m => m.Main) ? all : all.Select((m, n) => m with { Main = n == 0 }).ToList();
    }

    List<DesktopIcon> Files()
    {
        var all = _folder.Read(); bool Shows(string key) => Setting(Ding, key) == "true";
        if (Shows("show-trash")) all.Insert(0, new(Trash, "Trash", Trash, IconKind.System, 0, 0));
        if (Shows("show-home")) all.Insert(0, new(Home, Path.GetFileName(Home), Home, IconKind.System, 0, 0));
        return all;
    }

    static Spot? Saved(string file, Monitor main)
    {
        static Spot? Parse(string? s) { var p = s?.Split(','); return p is { Length: 2 } && double.TryParse(p[0], CultureInfo.InvariantCulture, out var x) && double.TryParse(p[1], CultureInfo.InvariantCulture, out var y) ? new((int)x, (int)y) : null; }
        return Parse(Gio.Note(file, Place)) ?? (Parse(Gio.Note(file, NewPlace)) is { } p ? new(p.X + main.Bounds.Left, p.Y + main.Bounds.Top) : null);
    }

    public DesktopState Read()
    {
        var monitors = Monitors(); var size = Setting(Ding, "icon-size"); var screens = monitors.Select(m => m.Screen(size)).ToList(); var main = monitors.FindIndex(m => m.Main);
        var icons = Files(); var seats = new Dictionary<string, Seat>();
        foreach (var i in icons)
            if (Saved(i.Path, monitors[main]) is { } s)
            {
                var n = monitors.FindIndex(m => m.Work.Contains(s.X, s.Y)); if (n < 0) n = Enumerable.Range(0, monitors.Count).MinBy(k => Far(monitors[k].Bounds, s));
                var (c, r) = monitors[n].CellAt(s, size); seats[i.Id] = new(n, c, r);
            }
        var corner = Setting(Ding, "start-corner") ?? "top-left"; Cells.Fill(seats, icons.Select(i => i.Id).Where(id => !seats.ContainsKey(id)).ToList(), main, screens[main].Grid, false, corner.EndsWith("right", StringComparison.Ordinal));
        var flags = DesktopState.SnapFlag; if (Setting(Ding, "keep-arranged") == "true") flags |= DesktopState.AutoArrangeFlag | KeepArranged; if (Setting(Ding, "keep-stacked") == "true") flags |= DesktopState.AutoArrangeFlag | KeepStacked;
        return new(icons.Select(i => { var s = seats[i.Id]; var at = screens[s.Screen].Grid.At(s.Column, s.Row); return i with { X = at.X, Y = at.Y, Category = Classifier.Classify(i) }; }).ToList(), screens, (int)(Monitor.Sizes(size).Icon * monitors[main].Zoom), flags) { FixedGrid = true, Scale = monitors[main].Zoom };
    }

    static long Far(Area a, Spot s) { long dx = s.X - (a.Left + a.Width / 2), dy = s.Y - (a.Top + a.Height / 2); return dx * dx + dy * dy; }

    public IReadOnlyList<string> Move(IReadOnlyDictionary<string, Spot> spots, bool? snap)
    {
        if (spots.Count == 0) return [];
        var state = Read(); var monitors = Monitors(); var size = Setting(Ding, "icon-size"); var main = monitors.First(m => m.Main);
        if ((state.Flags & KeepArranged) != 0) Set(Ding, "keep-arranged", "false"); if ((state.Flags & KeepStacked) != 0) Set(Ding, "keep-stacked", "false");
        // Icons that are not moving keep their cell unless a moving one needs it.
        var known = state.Icons.Select(i => i.Id).ToHashSet(); var wanted = spots.Where(p => known.Contains(p.Key)).Concat(state.Icons.Where(i => !spots.ContainsKey(i.Id)).Select(i => KeyValuePair.Create(i.Id, new Spot(i.X, i.Y))));
        var seats = Cells.Settle(wanted, state.Screens, s => state.ScreenOf(s.X, s.Y)); var stuck = spots.Keys.Where(id => !seats.ContainsKey(id)).ToHashSet();
        foreach (var (id, seat) in seats)
        {
            var at = monitors[seat.Screen].Corner(seat.Column, seat.Row, size);
            // Newer versions of the extension count from the main monitor and look at the second note first.
            if (!Gio.SetNote(id, Place, $"{at.X},{at.Y}") | !Gio.SetNote(id, NewPlace, $"{at.X - main.Bounds.Left},{at.Y - main.Bounds.Top}")) stuck.Add(id);
        }
        Done(); stuck.IntersectWith(spots.Keys); return stuck.ToList();
    }

    public IReadOnlyList<string> Restore(Snapshot snapshot)
    {
        var lost = Move(snapshot.Spots, null);
        if ((snapshot.ViewFlags & KeepArranged) != 0) Set(Ding, "keep-arranged", "true"); if ((snapshot.ViewFlags & KeepStacked) != 0) Set(Ding, "keep-stacked", "true");
        return lost;
    }

    /// <summary>The extension does not see a changed note by itself. A file that comes and goes makes it look at the Desktop again.</summary>
    public void Done()
    {
        try
        {
            if (!OperatingSystem.IsWindows() && Directory.EnumerateFiles(_folder.Path).FirstOrDefault(f => new FileInfo(f).LinkTarget is null) is { } any) { File.SetUnixFileMode(any, File.GetUnixFileMode(any)); return; }      // the same permissions again is enough
            var f = Path.Combine(_folder.Path, ".deskchin"); File.WriteAllText(f, ""); File.Delete(f);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }

    public (Picture Picture, string Stamp) Wallpaper(Screen on)
    {
        const string Background = "org.gnome.desktop.background"; var dark = Setting("org.gnome.desktop.interface", "color-scheme") == "prefer-dark";
        var file = Uri.TryCreate((dark ? Setting(Background, "picture-uri-dark") : null) is { Length: > 0 } d ? d : Setting(Background, "picture-uri"), UriKind.Absolute, out var uri) && uri.IsFile ? uri.LocalPath : null;
        if (file?.EndsWith(".xml", StringComparison.OrdinalIgnoreCase) == true) file = FromSlides(file);
        var options = Setting(Background, "picture-options") ?? "zoom"; var rgb = Color(Setting(Background, "primary-color")); if (options == "none" || !File.Exists(file)) file = null;
        var fit = options switch { "centered" => Fit.Centre, "scaled" => Fit.Inside, "stretched" => Fit.Stretch, "wallpaper" => Fit.Tile, _ => Fit.Fill };
        return (Images.Wallpaper(file, fit, rgb, on.Bounds.Width, on.Bounds.Height), $"{file}|{(file is null ? 0 : File.GetLastWriteTimeUtc(file).Ticks)}|{options}|{rgb:x}|{on.Bounds.Width}x{on.Bounds.Height}");
    }

    [GeneratedRegex(@"(/[^<>]+\.(?:png|jpe?g|webp|svg))\s*<", RegexOptions.IgnoreCase)] private static partial Regex Slide();
    /// <summary>A background that changes through the day: its first picture stands for all of them.</summary>
    static string? FromSlides(string xml) { try { return Slide().Match(File.ReadAllText(xml)) is { Success: true } m ? m.Groups[1].Value.Trim() : null; } catch (IOException) { return null; } }
    internal static uint Color(string? s) => s is ['#', ..] && s.Length == 7 && uint.TryParse(s.AsSpan(1), NumberStyles.HexNumber, null, out var c) ? c : 0x2c001e;

    public Picture? Artwork(string path, int size) => _folder.Artwork(path, size, path.EndsWith(".desktop", StringComparison.Ordinal) ? Gio.Note(path, Custom) : null);

    // ---- changing one icon ----

    /// <summary>Only launchers the user already allowed to run. Deskchin does not hand out that permission itself.</summary>
    public bool CanChange(DesktopIcon icon) => icon.Kind == IconKind.Shortcut && !OperatingSystem.IsWindows() && File.Exists(icon.Path) && Gio.Note(icon.Path, Trusted) == "true" && (File.GetUnixFileMode(icon.Path) & UnixFileMode.UserExecute) != 0;
    string IIconSlot.Read(string path, bool keep) => Gio.Note(path, Custom) ?? "";
    string IIconSlot.Set(string path, string png) { var uri = new Uri(png).AbsoluteUri; Put(path, uri); return uri; }
    void IIconSlot.Write(string path, string was) => Put(path, was.Length == 0 ? null : was);
    static void Put(string path, string? icon) { if (!Gio.SetNote(path, Custom, icon)) throw new IOException("The icon was not changed."); }
}
