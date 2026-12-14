using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;
using Deskchin.Core;
using Deskchin.Render;
using Deskchin.Shared;
namespace Deskchin.Platforms.Linux;

/// <summary>
/// KDE Plasma's desktop. Plasma keeps the cell of every icon in its settings, once for each screen size, and
/// has a small script language for changing them while it runs. Works with the monitor that holds the icons.
/// </summary>
public sealed partial class KdeDesktop : IDesktop, IIconSlot
{
    const string FolderView = "org.kde.plasma.folder", Entry = "Desktop Entry";
    static readonly int[] Sizes = [22, 32, 48, 64, 96, 128, 160, 192, 224, 256];
    readonly FileIconChanger _icons; DesktopFolder? _folder;

    public KdeDesktop(string dataFolder) => _icons = new(dataFolder, this);
    public IIconChanger Icons => _icons;
    public Task<T> Run<T>(Func<T> work) => Task.Run(work);

    static string ConfigFile(string name) => Path.Combine(Environment.GetEnvironmentVariable("XDG_CONFIG_HOME") is { Length: > 0 } c ? c : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".config"), name);
    static string Theme() => KeyFile.Open(ConfigFile("kdeglobals"))?.Get("Icons", "Theme") ?? KeyFile.Open(ConfigFile("kdedefaults/kdeglobals"))?.Get("Icons", "Theme") ?? "breeze";

    internal static bool NoAnimations => KeyFile.Open(ConfigFile("kdeglobals"))?.Get("KDE", "AnimationDurationFactor") == "0";

    // ---- talking to Plasma ----

    [GeneratedRegex("@@(.*?)@@", RegexOptions.Singleline)] private static partial Regex Marked();

    /// <summary>Runs a script inside Plasma. What it passes to say() comes back as JSON.</summary>
    static JsonElement? Script(string code)
    {
        // Plain ASCII both ways, so no tool in between can trip over quotes or Persian names.
        var script = "function say(x){print('@@'+encodeURIComponent(JSON.stringify(x))+'@@')} " + code; Command.Result r = default;
        foreach (var (tool, args) in new (string, string[])[]
        {
            ("gdbus", ["call", "--session", "--dest", "org.kde.plasmashell", "--object-path", "/PlasmaShell", "--method", "org.kde.PlasmaShell.evaluateScript", script]),
            ("dbus-send", ["--session", "--print-reply", "--dest=org.kde.plasmashell", "/PlasmaShell", "org.kde.PlasmaShell.evaluateScript", "string:" + script]),
            ("qdbus6", ["org.kde.plasmashell", "/PlasmaShell", "org.kde.PlasmaShell.evaluateScript", script]),
            ("qdbus", ["org.kde.plasmashell", "/PlasmaShell", "org.kde.PlasmaShell.evaluateScript", script]),
        }) { r = Command.Run(tool, args); if (r.Code != Command.Missing) break; }
        if (!r.Ok) throw new DesktopException(Trouble.NotShown, (r.Error + r.Out).Trim());
        return Marked().Match(r.Out) is { Success: true } m ? JsonDocument.Parse(Uri.UnescapeDataString(m.Groups[1].Value)).RootElement : null;
    }
    static string Js(string s) => "decodeURIComponent('" + Uri.EscapeDataString(s).Replace("'", "%27") + "')";

    internal sealed record Panel(int Screen, string Location, int Height, string Hiding, bool Floating);
    internal sealed record View(int Id, string Type, int Screen, int X, int Y, int Width, int Height, string Positions, int SortMode, int Arrangement, int Alignment, int IconSize, int LabelWidth, int TextLines, string Url, string Image, int Fill, string Color)
    {
        public string Key => $"{Width}x{Height}";
        public bool Rows => Arrangement == 0;
        /// <summary>Plasma turns its whole desktop around for a language that is read from the right.</summary>
        public bool Mirrored { get; init; }
        public bool FromRight => Alignment == 1 != Mirrored;
    }
    /// <param name="Unit">The height of Plasma's text, which its spacing comes from.</param>
    internal sealed record Plasma(string Version, int Unit, List<View> Desks, List<Panel> Panels) { public bool Old => Version.StartsWith("5.", StringComparison.Ordinal); }
    static readonly JsonSerializerOptions Read1 = new() { PropertyNameCaseInsensitive = true }, Write1 = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    const string Ask = """
        var all = []; try { all = desktopsForActivity(currentActivity()); } catch (e) {} if (!all || !all.length) all = desktops();
        var num = function (v, d) { var n = parseInt(v); return isNaN(n) ? d : n; }; var out = [];
        for (var i = 0; i < all.length; i++) { var d = all[i]; if (d.screen < 0) continue; var g = screenGeometry(d.screen); d.currentConfigGroup = ['General'];
          var o = { id: d.id, type: String(d.type), screen: d.screen, x: Math.round(g.x), y: Math.round(g.y), width: Math.round(g.width), height: Math.round(g.height), positions: String(d.readConfig('positions', '')), sortMode: num(d.readConfig('sortMode', 0), 0), arrangement: num(d.readConfig('arrangement', 0), 0), alignment: num(d.readConfig('alignment', 0), 0), iconSize: num(d.readConfig('iconSize', 3), 3), labelWidth: num(d.readConfig('labelWidth', 1), 1), textLines: num(d.readConfig('textLines', 2), 2), url: String(d.readConfig('url', 'desktop:/')) };
          d.currentConfigGroup = ['Wallpaper', String(d.wallpaperPlugin), 'General']; o.image = String(d.readConfig('Image', '')); o.fill = num(d.readConfig('FillMode', 2), 2); o.color = String(d.readConfig('Color', '')); out.push(o); }
        var bars = panels().map(function (p) { return { screen: p.screen, location: String(p.location), height: Math.round(p.height), hiding: String(p.hiding), floating: p.floating === true }; });
        say({ version: String(applicationVersion), unit: typeof gridUnit === 'number' ? gridUnit : 18, desks: out, panels: bars });
        """;

    static (Plasma Plasma, View View) Connect()
    {
        var answer = Script(Ask) ?? throw new DesktopException(Trouble.NotShown, "Plasma did not answer."); var plasma = answer.Deserialize<Plasma>(Read1)!;
        if (Mirrors(plasma.Old)) plasma = plasma with { Desks = plasma.Desks.Select(d => d with { Mirrored = true }).ToList() };
        var showing = plasma.Desks.Where(d => d.Type == FolderView).OrderBy(d => d.Screen).ToList(); if (showing.Count == 0) throw new DesktopException(Trouble.NoIcons);
        var home = showing.Count == 1 ? [] : Homes(); return (plasma, showing.OrderByDescending(d => home.Values.Count(s => s == d.Screen)).ThenBy(d => d.Screen).First());
    }

    static bool Mirrors(bool old)
    {
        Dictionary<string, string> its = [];
        try { if (Command.Run("pgrep", ["-x", "-n", "plasmashell"]).Out.Trim() is { Length: > 0 } id) its = File.ReadAllText($"/proc/{id}/environ").Split('\0').Where(v => v.Contains('=')).Select(v => v.Split('=', 2)).DistinctBy(v => v[0]).ToDictionary(v => v[0], v => v[1]); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        string[] folders = old ? ["/usr/share/qt5/translations", "/usr/share/qt/translations", "/usr/lib/qt5/translations", "/usr/lib/qt/translations"] : ["/usr/share/qt6/translations", "/usr/lib/qt6/translations", "/usr/lib64/qt6/translations"];
        return RightToLeft(v => its.Count > 0 ? its.GetValueOrDefault(v) : Environment.GetEnvironmentVariable(v), l => folders.Any(f => File.Exists($"{f}/qt_{l}.qm") || File.Exists($"{f}/qtbase_{l}.qm")));
    }
    /// <summary>The way KDE decides it: the first of the user's languages that Qt has a translation for.</summary>
    internal static bool RightToLeft(Func<string, string?> setting, Func<string, bool> translated)
    {
        var main = new[] { "LC_ALL", "LC_MESSAGES", "LANG" }.Select(setting).FirstOrDefault(v => !string.IsNullOrEmpty(v)) ?? "C"; if (main.Split('.')[0] is "C" or "POSIX") return false;
        foreach (var one in (setting("LANGUAGE") is { Length: > 0 } list ? list : main).Split(':', StringSplitOptions.RemoveEmptyEntries).Select(l => l.Split('.', '@')[0]))
        {
            var plain = one.Split('_')[0]; if (plain == "en") return false;
            if (translated(one) || translated(plain)) return plain is "fa" or "ar" or "he" or "iw" or "ur" or "ps" or "ckb" or "ug" or "yi" or "sd" or "dv";
        }
        return false;
    }

    /// <summary>On several monitors, Plasma remembers which one each icon belongs to.</summary>
    static Dictionary<string, int> Homes()
    {
        var parts = SplitList(KeyFile.Open(ConfigFile("plasma-org.kde.plasma.desktop-appletsrc"))?.Get("ScreenMapping", "screenMapping") ?? ""); var homes = new Dictionary<string, int>();
        for (var i = 0; i + 2 < parts.Count; i += 3) if (int.TryParse(parts[i + 1], out var screen)) homes[NameOf(parts[i])] = screen;
        return homes;
    }
    /// <summary>KDE separates with commas and writes a comma inside a value as "\,".</summary>
    internal static List<string> SplitList(string s)
    {
        var all = new List<string>(); var one = new System.Text.StringBuilder(); s = s.Replace(@"\\", @"\");
        for (var i = 0; i < s.Length; i++) if (s[i] == '\\' && i + 1 < s.Length) one.Append(s[++i]); else if (s[i] == ',') { all.Add(one.ToString()); one.Clear(); } else one.Append(s[i]);
        if (one.Length > 0 || all.Count > 0) all.Add(one.ToString()); return all;
    }
    /// <summary>"desktop:/My%25.txt" to "My%.txt". Newer versions write file:///home/.../Desktop/ instead.</summary>
    static string NameOf(string url) => Uri.UnescapeDataString(url[(url.LastIndexOf('/') + 1)..]);
    /// <summary>A name spelled the way Plasma spells it. An icon listed in any other way is treated as new and lands in the first free cell.</summary>
    internal static string UrlOf(string name, bool old) => "desktop:/" + string.Concat(name.Select(c => "%#?<>\"{}|^\\`".Contains(c) || !old && (c is '[' or ']') ? $"%{(int)c:X2}" : c.ToString()));

    // ---- the grid ----

    /// <summary>What the panels leave free, and the cells Plasma makes of it.</summary>
    internal static Screen Measure(Plasma p, View d)
    {
        int left = 0, top = 0, right = 0, bottom = 0;
        foreach (var b in p.Panels.Where(b => b.Screen == d.Screen && b.Hiding != "autohide"))
        {
            var thick = b.Height + (b.Floating ? 8 : 0);
            switch (b.Location) { case "left": left = Math.Max(left, thick); break; case "right": right = Math.Max(right, thick); break; case "top": top = Math.Max(top, thick); break; default: bottom = Math.Max(bottom, thick); break; }
        }
        var work = new Area(d.X + left, d.Y + top, d.Width - left - right, d.Height - top - bottom); var icon = Sizes[Math.Clamp(d.IconSize, 0, Sizes.Length - 1)];
        int unit = p.Old ? Math.Max(p.Unit, 8) : 18, small = p.Old ? Math.Max(2, unit / 4) : 4, line = Math.Max(p.Unit, 12);
        var width = Math.Max(icon + 2 * unit + 2 * small, 16 * (d.LabelWidth * 2 + 4)); var height = icon + line * d.TextLines + (p.Old ? 4 : 3) * small;
        int columns = Math.Max(1, work.Width / width), rows = Math.Max(1, work.Height / height);
        // Plasma writes down how many cells it has in a line. Trust that when it is close; it may be from before a change of icon size.
        if (Places(d).Line is { } told && Math.Abs(told - (d.Rows ? columns : rows)) <= 1) { if (d.Rows) columns = told; else rows = told; }
        int cw = work.Width / columns, ch = work.Height / rows;
        var first = work.Left + (d.FromRight ? work.Width - columns * cw : 0);                                                      // what is left over stays at the far end
        return new(new(first, work.Top, columns * cw, rows * ch, cw, ch, (cw - icon) / 2, 2 * small), new(d.X, d.Y, d.Width, d.Height), new(d.X, d.Y), true);
    }

    static Dictionary<string, List<string>> Saved(View d)
    {
        if (!d.Positions.TrimStart().StartsWith('{')) return [];
        // Plasma 5 writes "\," where JSON has a comma. A backslash in a name is written as %5C, so this cannot hit one.
        try { return JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(d.Positions.Replace(@"\,", ","))!.Where(p => p.Value.ValueKind == JsonValueKind.Array).ToDictionary(p => p.Key, p => p.Value.EnumerateArray().Select(e => e.ToString()).ToList()); }
        catch (JsonException) { return []; }
    }

    /// <summary>Saved cells. Plasma lists them as: lines, cells in a line, then name, line and place in the line for every icon.</summary>
    internal static (int? Line, Dictionary<string, (int Line, int At)> Cells) Places(View d)
    {
        var cells = new Dictionary<string, (int, int)>(); var list = d.Positions.TrimStart().StartsWith('{') ? Saved(d).GetValueOrDefault(d.Key) ?? [] : SplitList(d.Positions);
        if (list.Count < 2 || (list.Count - 2) % 3 != 0 || !int.TryParse(list[1], out var line) || line < 1) return (null, cells);
        for (var i = 2; i + 2 < list.Count; i += 3) if (int.TryParse(list[i + 1], out var stripe) && int.TryParse(list[i + 2], out var at)) cells[NameOf(list[i])] = (stripe, at);
        return (line, cells);
    }

    /// <summary>Lines run across the screen or down it, and start at the left or the right.</summary>
    static (int Column, int Row) Cell(View d, Grid g, int line, int at) { var (c, r) = d.Rows ? (at, line) : (line, at); return (Math.Clamp(d.FromRight ? g.Columns - 1 - c : c, 0, g.Columns - 1), Math.Clamp(r, 0, g.Rows - 1)); }
    static (int Line, int At) Line(View d, Grid g, int column, int row) { if (d.FromRight) column = g.Columns - 1 - column; return d.Rows ? (row, column) : (column, row); }

    /// <summary>The whole positions setting with this screen size's part replaced.</summary>
    internal static string Compose(View d, Grid g, bool old, IEnumerable<(string Name, int Column, int Row)> cells)
    {
        var all = Saved(d); var list = new List<string> { (d.Rows ? g.Rows : g.Columns).ToString(), (d.Rows ? g.Columns : g.Rows).ToString() };
        foreach (var (name, column, row) in cells) { var (line, at) = Line(d, g, column, row); list.Add(UrlOf(name, old)); list.Add(line.ToString()); list.Add(at.ToString()); }
        all[d.Key] = list; return JsonSerializer.Serialize(all, Write1);
    }

    // ---- reading ----

    static string FolderOf(View d) => d.Url.StartsWith("file:", StringComparison.Ordinal) && Uri.TryCreate(d.Url, UriKind.Absolute, out var u) ? u.LocalPath : d.Url.StartsWith('/') ? d.Url : DesktopFolder.Default;
    DesktopFolder Files(View d) { var path = FolderOf(d).TrimEnd('/'); if (_folder?.Path != path) _folder = new(path, Theme); return _folder; }

    public DesktopState Read() { var (p, d) = Connect(); return Read(p, d); }
    DesktopState Read(Plasma p, View d)
    {
        var screen = Measure(p, d); var g = screen.Grid; var icons = Files(d).Read(); var sorted = d.SortMode != -1;
        if (p.Desks.Count(x => x.Type == FolderView) > 1) { var home = Homes(); icons = icons.Where(i => home.GetValueOrDefault(Path.GetFileName(i.Path), d.Screen) == d.Screen).ToList(); }
        var seats = new Dictionary<string, Seat>(); var saved = sorted ? [] : Places(d).Cells;
        foreach (var i in icons) if (saved.TryGetValue(Path.GetFileName(i.Path), out var at)) { var (c, r) = Cell(d, g, at.Line, at.At); seats[i.Id] = new(0, c, r); }
        var missing = Order(icons, CultureInfo.CurrentUICulture).Select(i => i.Id).Where(id => !seats.ContainsKey(id)).ToList(); Cells.Fill(seats, missing, 0, g, d.Rows, d.FromRight);
        var flags = DesktopState.SnapFlag | (sorted ? DesktopState.AutoArrangeFlag : 0) | ((uint)(d.SortMode + 1) & 0xff) << 8;
        return new(icons.Select(i => { var s = seats[i.Id]; var at = g.At(s.Column, s.Row); return i with { X = at.X, Y = at.Y, Category = Classifier.Classify(i) }; }).ToList(), [screen], Sizes[Math.Clamp(d.IconSize, 0, Sizes.Length - 1)], flags) { FixedGrid = true };
    }

    /// <summary>Plasma's own order: folders first, then by name as the user's language sorts. Without a language, capitals come first.</summary>
    internal static IEnumerable<DesktopIcon> Order(IEnumerable<DesktopIcon> icons, CultureInfo language) =>
        icons.OrderBy(i => i.Kind != IconKind.Folder).ThenBy(i => i.Name, language.Name.Length == 0 ? StringComparer.Ordinal : StringComparer.Create(language, false));

    // ---- moving ----

    static void Write(View d, string code) { Script($"var d = desktopById({d.Id}); d.currentConfigGroup = ['General']; {code} d.reloadConfig();"); Thread.Sleep(450); }

    public IReadOnlyList<string> Move(IReadOnlyDictionary<string, Spot> spots, bool? snap)
    {
        if (spots.Count == 0) return [];
        var (p, d) = Connect(); var state = Read(p, d); var known = state.Icons.Select(i => i.Id).ToHashSet();
        // Icons that are not moving keep their cell unless a moving one needs it.
        var wanted = spots.Where(s => known.Contains(s.Key)).Concat(state.Icons.Where(i => !spots.ContainsKey(i.Id)).Select(i => KeyValuePair.Create(i.Id, new Spot(i.X, i.Y)))).ToList();
        if (d.SortMode != -1) { Write(d, "d.writeConfig('sortMode', -1);"); d = Connect().View; }                                    // Plasma may save cells of its own here, so read again
        var seats = Place(p, d, state.Screens[0], wanted);
        if (p.Old)
        {
            // Plasma 5 writes down the real number of cells in a line. When ours was off by one, seat everyone again.
            d = Connect().View; var real = Measure(p, d); if (real.Grid.Columns != state.Screens[0].Grid.Columns || real.Grid.Rows != state.Screens[0].Grid.Rows) seats = Place(p, d, real, wanted);
        }
        return spots.Keys.Where(id => !seats.ContainsKey(id)).ToList();
    }

    static Dictionary<string, Seat> Place(Plasma p, View d, Screen screen, List<KeyValuePair<string, Spot>> wanted)
    {
        var seats = Cells.Settle(wanted, [screen], _ => 0); var write = $"d.writeConfig('positions', {Js(Compose(d, screen.Grid, p.Old, seats.Select(s => (Path.GetFileName(s.Key), s.Value.Column, s.Value.Row))))}); d.writeConfig('lastResolution', '{d.Key}');";
        Write(d, write); if (p.Old) return seats;                                                                                    // Plasma 5 follows the setting by itself
        Write(d, "d.writeConfig('sortMode', 0);"); Write(d, write + " d.writeConfig('sortMode', -1);"); return seats;                 // Plasma 6 reads it when its own sorting goes off
    }

    public IReadOnlyList<string> Restore(Snapshot snapshot)
    {
        if ((snapshot.ViewFlags & DesktopState.AutoArrangeFlag) == 0) return Move(snapshot.Spots, null);
        Write(Connect().View, $"d.writeConfig('sortMode', {(int)(snapshot.ViewFlags >> 8 & 0xff) - 1});"); return [];
    }

    void IIconSlot.Done() { }

    // ---- wallpaper ----

    public (Picture Picture, string Stamp) Wallpaper(Screen on)
    {
        var d = Connect().View; var file = WallpaperFile(d.Image, on.Bounds.Width, on.Bounds.Height); var rgb = Rgb(d.Color);
        var fit = d.Fill switch { 0 => Fit.Stretch, 1 => Fit.Inside, 3 or 4 or 5 => Fit.Tile, 6 => Fit.Centre, _ => Fit.Fill };
        return (Images.Wallpaper(file, fit, rgb, on.Bounds.Width, on.Bounds.Height), $"{file}|{(file is null ? 0 : File.GetLastWriteTimeUtc(file).Ticks)}|{d.Fill}|{rgb:x}|{on.Bounds.Width}x{on.Bounds.Height}");
    }
    static uint Rgb(string s) { if (s.StartsWith('#')) return GnomeDesktop.Color(s.Length == 9 ? "#" + s[3..] : s); var p = s.Split(',').Select(x => uint.TryParse(x, out var n) ? n & 255 : 0).ToArray(); return p.Length >= 3 ? p[0] << 16 | p[1] << 8 | p[2] : 0x1d99f3; }

    /// <summary>A wallpaper is a picture, or a folder with the same picture in many sizes.</summary>
    static string? WallpaperFile(string image, int width, int height)
    {
        var path = image.StartsWith("file:", StringComparison.Ordinal) && Uri.TryCreate(image, UriKind.Absolute, out var u) ? u.LocalPath : image.Length > 0 ? image : "/usr/share/wallpapers/Next"; if (File.Exists(path)) return path;
        var folder = new[] { Path.Combine(path, "contents/images"), path }.FirstOrDefault(Directory.Exists); if (folder is null) return null;
        static (int W, int H) Size(string f) { var p = Path.GetFileNameWithoutExtension(f).Split('x'); return p.Length == 2 && int.TryParse(p[0], out var w) && int.TryParse(p[1], out var h) && h > 0 ? (w, h) : (0, 0); }
        return Directory.EnumerateFiles(folder).Where(f => Path.GetExtension(f).ToLowerInvariant() is ".png" or ".jpg" or ".jpeg" or ".webp" or ".svg").OrderBy(f => { var (w, h) = Size(f); return w == 0 ? 9 : Math.Abs((double)w / h - (double)width / height) * 4 + (w < width ? 2 : 0) + w / 100000.0; }).FirstOrDefault();
    }

    public Picture? Artwork(string path, int size) => (_folder ??= new(Path.GetDirectoryName(path)!, Theme)).Artwork(path, size);

    // ---- changing one icon: the Icon line of the launcher on the desktop, never of the one in the menu ----

    public bool CanChange(DesktopIcon icon) => icon.Kind == IconKind.Shortcut && icon.Path.EndsWith(".desktop", StringComparison.Ordinal) && new FileInfo(icon.Path) is { Exists: true, LinkTarget: null, IsReadOnly: false };
    string IIconSlot.Read(string path, bool keep) => KeyFile.Open(path)?.Get(Entry, "Icon") ?? "";
    string IIconSlot.Set(string path, string png) { Put(path, png); return png; }
    void IIconSlot.Write(string path, string was) => Put(path, was.Length == 0 ? null : was);
    /// <summary>Plasma 6 only notices a launcher that is replaced, not one that is written over.</summary>
    static void Put(string path, string? icon)
    {
        var fresh = Path.Combine(Path.GetDirectoryName(path)!, ".deskchin-" + Path.GetFileName(path)); File.WriteAllText(fresh, KeyFile.With(File.ReadAllText(path), Entry, "Icon", icon));
        if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(fresh, File.GetUnixFileMode(path)); File.Move(fresh, path, true);
    }
}
