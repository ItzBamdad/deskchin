using System.Globalization;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Deskchin.Core;
using Deskchin.Render;
using Deskchin.Shared;
namespace Deskchin.Platforms.Mac;

/// <summary>
/// The Mac's desktop, which Finder draws. Finder has a documented script command for the position of every icon,
/// so Deskchin asks Finder for everything. macOS asks the user once whether Deskchin may do that.
/// </summary>
public sealed partial class MacDesktop : IDesktop, IIconSlot
{
    // Finder's "Sort By" and "Use Stacks" settings, kept in the snapshot so Put back can set them again.
    static readonly string[] Arrangements = ["not arranged", "snap to grid", "arranged by name", "arranged by modification date", "arranged by creation date", "arranged by size", "arranged by kind", "arranged by label"];
    static readonly string[] Stacks = ["None", "Kind", "Date Last Opened", "Date Added", "Date Modified", "Date Created", "Tags"];
    const string Finder = "tell application \"Finder\"\n", End = "\nend tell";
    readonly FileIconChanger _icons; readonly string _cache; List<Item> _items = []; List<Display> _displays = [];

    public MacDesktop(string dataFolder) { _cache = Path.Combine(dataFolder, "cache"); _icons = new(dataFolder, this); }
    public IIconChanger Icons => _icons;
    public Task<T> Run<T>(Func<T> work) => Task.Run(work);

    // ---- scripts ----

    static string Script(string code, string[] arguments, bool java = false)
    {
        var r = Command.Run("osascript", [.. java ? new[] { "-l", "JavaScript" } : [], "-", .. arguments], code, 120); if (r.Ok) return r.Out.TrimEnd('\n');
        throw new DesktopException(r.Error.Contains("-1743", StringComparison.Ordinal) || r.Error.Contains("-1744", StringComparison.Ordinal) ? Trouble.NoPermission : r.Error.Contains("-600", StringComparison.Ordinal) || r.Error.Contains("-609", StringComparison.Ordinal) || r.Error.Contains("-1712", StringComparison.Ordinal) ? Trouble.NotShown : Trouble.Unknown, r.Error.Trim());
    }
    static string Apple(string code) => Script(code, []);
    static string Java(string code, params string[] arguments) => Script(code, arguments, true);
    static string Quote(string s) => "\"" + s.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";

    /// <summary>One thing on the desktop as Finder describes it. Its place is the middle of the picture, or -1, -1 when Finder has not decided yet.</summary>
    internal sealed record Item(string Name, string Shown, string Class, int X, int Y, string Url)
    {
        public string Path => Uri.TryCreate(Url, UriKind.Absolute, out var u) && u.IsFile ? (u.LocalPath.Length > 1 ? u.LocalPath.TrimEnd('/') : "/") : Url;
    }
    sealed record Look(string Arrangement, int IconSize, int TextSize, int Spacing, string Stack);
    internal sealed record Display(double X, double Y, double W, double H, double WorkX, double WorkY, double WorkW, double WorkH, double Scale, string? Wall, int Scaling, bool Clip, double[] Fill);

    const string AskFinder = """
        set fs to character id 31
        set rs to character id 30
        tell application "Finder"
          set o to icon view options of window of desktop
          set r to (arrangement of o as text) & fs & (icon size of o) & fs & (text size of o) & rs
          if (count of items of desktop) > 0 then
            set n to name of every item of desktop
            set d to displayed name of every item of desktop
            set u to URL of every item of desktop
            set p to desktop position of every item of desktop
            set c to class of every item of desktop
          else
            set n to {}
          end if
        end tell
        repeat with i from 1 to count of n
          set q to item i of p
          set r to r & (item i of n) & fs & (item i of d) & fs & ((item i of c) as text) & fs & (item 1 of q) & fs & (item 2 of q) & fs & (item i of u) & rs
        end repeat
        return r
        """;

    internal static (string[] Look, List<Item> Items) Parse(string answer)
    {
        var rows = answer.Split('\u001e', StringSplitOptions.RemoveEmptyEntries).Select(r => r.Trim('\n').Split('\u001f')).ToList(); int N(string s) => double.TryParse(s.Replace(',', '.'), CultureInfo.InvariantCulture, out var n) ? (int)Math.Round(n) : 0;
        return (rows.Count > 0 ? rows[0] : ["not arranged", "64", "12"], rows.Skip(1).Where(r => r.Length == 6).Select(r => new Item(r[0], r[1], r[2], N(r[3]), N(r[4]), r[5])).ToList());
    }

    [GeneratedRegex(@"gridSpacing = ""?([\d.]+)")] private static partial Regex Spacing();
    [GeneratedRegex(@"GroupBy = ""?([^"";\n]+)")] private static partial Regex GroupBy();

    static (Look Look, List<Item> Items) Ask()
    {
        var (o, items) = Parse(Apple(AskFinder)); var more = Command.Run("defaults", ["read", "com.apple.finder", "DesktopViewSettings"]).Out;
        var spacing = Spacing().Match(more) is { Success: true } s && double.TryParse(s.Groups[1].Value, CultureInfo.InvariantCulture, out var n) ? (int)n : 54; var stack = GroupBy().Match(more) is { Success: true } g ? g.Groups[1].Value.Trim() : "None";
        return (new(o[0], int.TryParse(o.ElementAtOrDefault(1), out var icon) && icon > 0 ? icon : 64, int.TryParse(o.ElementAtOrDefault(2), out var text) && text > 0 ? text : 12, spacing, stack), items);
    }

    const string AskDisplays = """
        ObjC.import('AppKit');
        function run() {
          var s = $.NSScreen.screens, w = $.NSWorkspace.sharedWorkspace, out = [], H = s.objectAtIndex(0).frame.size.height;
          for (var i = 0; i < s.count; i++) {
            var x = s.objectAtIndex(i), f = x.frame, v = x.visibleFrame, u = w.desktopImageURLForScreen(x), o = w.desktopImageOptionsForScreen(x), scaling = 3, clip = true, fill = [0, 0, 0];
            try { var k = o.objectForKey($.NSWorkspaceDesktopImageScalingKey); if (!k.isNil()) scaling = Number(ObjC.unwrap(k)); } catch (e) {}
            try { var c = o.objectForKey($.NSWorkspaceDesktopImageAllowClippingKey); if (!c.isNil()) clip = Boolean(ObjC.unwrap(c)); } catch (e) {}
            try { var b = o.objectForKey($.NSWorkspaceDesktopImageFillColorKey); if (!b.isNil()) { b = b.colorUsingColorSpace($.NSColorSpace.sRGBColorSpace); fill = [b.redComponent, b.greenComponent, b.blueComponent]; } } catch (e) {}
            out.push({ X: f.origin.x, Y: H - f.origin.y - f.size.height, W: f.size.width, H: f.size.height, WorkX: v.origin.x, WorkY: H - v.origin.y - v.size.height, WorkW: v.size.width, WorkH: v.size.height, Scale: x.backingScaleFactor, Wall: u.isNil() ? null : ObjC.unwrap(u.path), Scaling: scaling, Clip: clip, Fill: fill });
          }
          return JSON.stringify(out);
        }
        """;

    // ---- the grid ----

    /// <summary>
    /// Finder places icons freely, so the grid is ours. It has the size of Finder's own cells, which are 124 by 112
    /// points for 64 point icons, stretched a little so that the cells reach both edges of the screen.
    /// </summary>
    internal static Screen Measure(Display d, bool main, int icon, int text, int spacing)
    {
        var roomy = Math.Clamp(spacing / 54.0, .6, 2); var label = Math.Max(0, text - 12) * 3; const int Edge = 4;
        int left = (int)d.WorkX + Edge, top = (int)d.WorkY, width = (int)d.WorkW - 2 * Edge, height = (int)d.WorkH;
        int columns = Math.Max(1, (int)(width / (icon + 60 * roomy + label))), rows = Math.Max(1, (int)(height / (icon + 48 * Math.Max(roomy, .85) + label)));
        int cw = width / columns, ch = height / rows; var bounds = new Area((int)d.X, (int)d.Y, (int)d.W, (int)d.H);
        return new(new(left, top, columns * cw, rows * ch, cw, ch, (cw - icon) / 2, 8), bounds, new(bounds.Left, bounds.Top), main);
    }

    static IconKind KindOf(Item i) => i.Class switch
    {
        "disk" => IconKind.System, "folder" => IconKind.Folder, "alias file" or "application file" or "internet location file" => IconKind.Shortcut,
        _ => Path.GetExtension(i.Path).ToLowerInvariant() is ".app" or ".webloc" or ".inetloc" or ".url" ? IconKind.Shortcut : IconKind.File,
    };

    public DesktopState Read()
    {
        var finder = Task.Run(Ask); _displays = JsonSerializer.Deserialize<List<Display>>(Java(AskDisplays)) ?? []; (var look, _items) = finder.GetAwaiter().GetResult();
        if (_displays.Count == 0) throw new DesktopException(Trouble.NotShown, "macOS reports no display.");
        var screens = _displays.Select((d, n) => Measure(d, n == 0, look.IconSize, look.TextSize, look.Spacing)).OrderBy(s => s.Bounds.Left).ThenBy(s => s.Bounds.Top).ToList(); var main = screens.FindIndex(s => s.Main);
        var targets = Prepare(_items.Where(i => i.Class != "disk").ToList()); var seats = new Dictionary<string, Seat>(); var half = look.IconSize / 2;
        var arrange = Math.Max(0, Array.IndexOf(Arrangements, look.Arrangement)); var stack = Math.Max(0, Array.IndexOf(Stacks, look.Stack)); var sorted = arrange > 1 || stack > 0;
        foreach (var i in _items) if (i.X != -1 || i.Y != -1) { var s = new Spot(i.X - half, i.Y - half); var n = screens.FindIndex(x => x.Bounds.Contains(i.X, i.Y)); var (c, r) = screens[Math.Max(n, 0)].Grid.CellOf(s); seats[i.Path] = new(Math.Max(n, 0), c, r); }
        // Finder fills the desktop from the top right, column by column.
        var lost = _items.Where(i => !seats.ContainsKey(i.Path)).Select(i => i.Path).Distinct().ToList(); Cells.Fill(seats, lost, main, screens[main].Grid, false, true);
        var icons = _items.DistinctBy(i => i.Path).Select(i =>
        {
            var seat = seats[i.Path]; var at = lost.Contains(i.Path) ? screens[seat.Screen].Grid.At(seat.Column, seat.Row) : new Spot(i.X - half, i.Y - half); var kind = KindOf(i);
            var icon = new DesktopIcon(i.Path, i.Shown.Length > 0 ? i.Shown : i.Name, i.Path, kind, at.X, at.Y, kind == IconKind.Shortcut ? targets.GetValueOrDefault(i.Path, i.Path) : null); return icon with { Category = Classifier.Classify(icon) };
        }).ToList();
        var flags = (sorted ? DesktopState.AutoArrangeFlag : 0) | (arrange == 1 ? DesktopState.SnapFlag : 0) | (uint)arrange << 8 | (uint)stack << 16;
        return new(icons, screens, look.IconSize, flags) { Scale = _displays.Max(d => d.Scale) };
    }

    // ---- moving ----

    /// <summary>The script that places icons. One that fails does not stop the others.</summary>
    internal static string MoveScript(IEnumerable<(Item Item, Spot Centre)> moves) => Finder + string.Concat(moves.Select(m => $"try\nset desktop position of {(m.Item.Class == "disk" ? "disk" : "item")} {Quote(m.Item.Name)}{(m.Item.Class == "disk" ? "" : " of desktop")} to {{{m.Centre.X}, {m.Centre.Y}}}\nend try\n")) + "end tell";

    static void Arrange(int arrangement) => Apple(Finder + "set arrangement of icon view options of window of desktop to " + Arrangements[arrangement] + End);

    /// <summary>
    /// Finder answers that its sorting or Stacks are off as soon as a script says so, but the screen only follows once
    /// Finder starts again. It is asked to quit, never forced: it saves the place of every icon then, and it may be copying files.
    /// </summary>
    /// <param name="was">The Stacks setting now, for when Finder stays.</param>
    static void StartAgain(int was, int stack)
    {
        static string Running() => Command.Run("pgrep", ["-x", "Finder"]).Out.Trim(); static void Set(int s) => Command.Run("defaults", ["write", "com.apple.finder", "DesktopViewSettings", "-dict-add", "GroupBy", Stacks[s]]);
        if (stack != was) Set(stack); var old = Running();                                                                          // before it quits, because macOS opens a new one within half a second
        Command.Run("osascript", ["-e", "ignoring application responses", "-e", "tell application \"Finder\" to quit", "-e", "end ignoring"]);
        for (var i = 0; old.Length > 0 && Running() == old; i++) { if (i == 40) { if (stack != was) Set(was); throw new DesktopException(Trouble.Busy); } Thread.Sleep(250); }
        for (var i = 0; Running().Length == 0; i++) { if (i == 8) { Command.Run("open", ["-g", "-a", "Finder"]); break; } Thread.Sleep(250); }
        for (var i = 0; i < 40; i++) { Thread.Sleep(500); try { Apple(Finder + "count of items of desktop" + End); Thread.Sleep(1500); return; } catch (DesktopException e) when (e.Why is Trouble.NotShown or Trouble.Unknown) { } }
    }

    public IReadOnlyList<string> Move(IReadOnlyDictionary<string, Spot> spots, bool? snap)
    {
        if (spots.Count == 0) return [];
        var state = Read(); int arrangement = (int)(state.Flags >> 8 & 0xff), stack = (int)(state.Flags >> 16 & 0xff); var half = state.IconSize / 2;
        var wanted = snap switch { true => 1, false => 0, _ => arrangement > 1 ? 0 : arrangement }; if (wanted != arrangement || stack > 0) Arrange(wanted);
        if (arrangement > 1 || stack > 0) try { StartAgain(stack, 0); } catch (DesktopException) { Arrange(arrangement); throw; }
        var moves = _items.DistinctBy(i => i.Path).Where(i => spots.ContainsKey(i.Path)).Select(i => (i, new Spot(spots[i.Path].X + half, spots[i.Path].Y + half))).ToList(); if (moves.Count > 0) Apple(MoveScript(moves));
        var grid = state.Screens[state.MainScreen].Grid; return Misplaced(moves, spots, wanted == 1 ? Math.Min(grid.CellWidth, grid.CellHeight) / 2 : 3);
    }

    IReadOnlyList<string> Misplaced(List<(Item Item, Spot Centre)> moves, IReadOnlyDictionary<string, Spot> spots, int slack)
    {
        for (var attempt = 0; ; attempt++)
        {
            Thread.Sleep(200); var now = Ask().Items.DistinctBy(i => i.Path).ToDictionary(i => i.Path);
            var off = moves.Where(m => !now.TryGetValue(m.Item.Path, out var i) || Math.Abs(i.X - m.Centre.X) > slack || Math.Abs(i.Y - m.Centre.Y) > slack).ToList();
            if (off.Count == 0 || attempt == 1) return [.. off.Select(m => m.Item.Path), .. spots.Keys.Where(id => moves.All(m => m.Item.Path != id))];
            Apple(MoveScript(off));                                                                  // Finder can miss a few right after it changed its settings
        }
    }

    public IReadOnlyList<string> Restore(Snapshot snapshot)
    {
        int arrangement = Math.Min((int)(snapshot.ViewFlags >> 8 & 0xff), Arrangements.Length - 1), stack = Math.Min((int)(snapshot.ViewFlags >> 16 & 0xff), Stacks.Length - 1);
        var lost = Move(snapshot.Spots, false); if (arrangement > 0) Arrange(arrangement); if (arrangement > 1 || stack > 0) StartAgain(0, stack); return lost;
    }

    // ---- pictures ----

    string ArtFile(string path) => Path.Combine(_cache, Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(path + "|" + Stamp(path) + Dress(path))))[..20].ToLowerInvariant() + ".png");
    /// <summary>Tells one custom icon from another. Giving a file an icon does not change its date.</summary>
    static string Dress(string path) => Worn(path) is { } fork ? "|" + Convert.ToHexString(SHA256.HashData(fork)) : "";
    static byte[]? Worn(string path) => OperatingSystem.IsMacOS() && Attribute(path, Info) is { Length: >= 10 } i && (i[8] & 4) != 0 ? Attribute(path, Fork) : null;
    /// <summary>The icon inside a resource fork: "icns", its length, then the pictures.</summary>
    internal static byte[]? Icns(byte[]? fork)
    {
        if (fork is null) return null; var all = fork.AsSpan();
        for (var at = 0; all[at..].IndexOf("icns"u8) is >= 0 and var next; at += next + 4) { var one = all[(at + next)..]; if (one.Length > 8 && System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(one[4..]) is > 8 and var size && size <= one.Length) return one[..size].ToArray(); }
        return null;
    }
    static long Stamp(string path) { try { return Directory.Exists(path) ? Directory.GetLastWriteTimeUtc(path).Ticks : File.GetLastWriteTimeUtc(path).Ticks; } catch (IOException) { return 0; } }

    /// <summary>Saves the icon of every new item in one go, and finds out what the aliases point at. Starting a script for each icon would take seconds.</summary>
    Dictionary<string, string> Prepare(List<Item> items)
    {
        Directory.CreateDirectory(_cache); var jobs = items.Select(i => new { path = i.Path, png = File.Exists(ArtFile(i.Path)) ? "" : ArtFile(i.Path), icon = Own(i.Path), alias = i.Class == "alias file" }).Where(j => j.png.Length > 0 || j.alias).ToList();
        var targets = new Dictionary<string, string>(); foreach (var i in items.Where(i => i.Class == "internet location file" || Path.GetExtension(i.Path) is ".webloc" or ".url")) targets[i.Path] = Address(i.Path);
        if (jobs.Count == 0) return targets;
        var list = Path.Combine(_cache, "jobs.json"); File.WriteAllText(list, JsonSerializer.Serialize(jobs));
        foreach (var (path, target) in JsonSerializer.Deserialize<Dictionary<string, string>>(Java(SaveIcons, list)) ?? []) targets[path] = target;
        foreach (var j in jobs.Where(j => j.icon.Length > 0)) File.Delete(j.icon); return targets;
    }
    /// <summary>For a while after an icon was changed, macOS answers with the old one. So an icon that a file carries itself is read from the file.</summary>
    string Own(string path) { var art = ArtFile(path); if (File.Exists(art) || Icns(Worn(path)) is not { } icon) return ""; File.WriteAllBytes(art + ".icns", icon); return art + ".icns"; }

    // 256 = do not ask the user anything, 512 = do not connect to a server.
    const string SaveIcons = """
        ObjC.import('AppKit');
        function png(image, size, file) {
          var rep = $.NSBitmapImageRep.alloc.initWithBitmapDataPlanesPixelsWidePixelsHighBitsPerSampleSamplesPerPixelHasAlphaIsPlanarColorSpaceNameBytesPerRowBitsPerPixel(null, size, size, 8, 4, true, false, $.NSDeviceRGBColorSpace, 0, 0);
          $.NSGraphicsContext.saveGraphicsState; $.NSGraphicsContext.setCurrentContext($.NSGraphicsContext.graphicsContextWithBitmapImageRep(rep));
          image.drawInRectFromRectOperationFraction($.NSMakeRect(0, 0, size, size), $.NSZeroRect, $.NSCompositingOperationCopy, 1.0);
          $.NSGraphicsContext.restoreGraphicsState;
          return rep.representationUsingTypeProperties($.NSBitmapImageFileTypePNG, $()).writeToFileAtomically(file, true);
        }
        function run(a) {
          var jobs = JSON.parse(ObjC.unwrap($.NSString.stringWithContentsOfFileEncodingError(a[0], $.NSUTF8StringEncoding, $()))), w = $.NSWorkspace.sharedWorkspace, out = {};
          jobs.forEach(function (j) {
            try { if (j.png) { var own = j.icon ? $.NSImage.alloc.initWithContentsOfFile(j.icon) : null; png(own && !own.isNil() ? own : w.iconForFile(j.path), 256, j.png); } } catch (e) {}
            if (j.alias) try { var t = $.NSURL.URLByResolvingAliasFileAtURLOptionsError($.NSURL.fileURLWithPath(j.path), 256 | 512, $()); if (!t.isNil()) out[j.path] = ObjC.unwrap(t.path); } catch (e) {}
          });
          return JSON.stringify(out);
        }
        """;

    [GeneratedRegex(@"https?://[^\s<>""\x00-\x1f]+")] private static partial Regex Link();
    static string Address(string file) { try { return Link().Matches(File.ReadAllText(file)).Select(m => m.Value).FirstOrDefault(u => !u.Contains("apple.com/DTDs", StringComparison.Ordinal)) ?? "http://"; } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return "http://"; } }

    public Picture? Artwork(string path, int size)
    {
        if (Path.GetExtension(path).ToLowerInvariant() is ".png" or ".jpg" or ".jpeg" or ".gif" or ".webp" or ".bmp" && new FileInfo(path) is { Exists: true, Length: < 30_000_000 } && Images.Square(path, size) is { } own) return own;       // Finder shows a preview of pictures
        var file = ArtFile(path); if (!File.Exists(file)) Prepare([new("", "", "", 0, 0, new Uri(path).AbsoluteUri)]); return Images.Load(file)?.Resize(size, size);
    }

    public (Picture Picture, string Stamp) Wallpaper(Screen on)
    {
        var d = _displays.FirstOrDefault(d => (int)d.X == on.Corner.X && (int)d.Y == on.Corner.Y); int w = on.Bounds.Width, h = on.Bounds.Height; if (d is null) return (Images.Wallpaper(null, Fit.Fill, 0, w, h), "none");
        var rgb = d.Fill.Aggregate(0u, (sum, c) => sum << 8 | (uint)Math.Round(Math.Clamp(c, 0, 1) * 255)); var stamp = $"{d.Wall}|{(d.Wall is null ? 0 : Stamp(d.Wall))}|{d.Scaling}|{d.Clip}|{rgb:x}|{w}x{h}";
        // Numbers of NSImageScaling: 0 shrink to fit, 1 stretch, 2 keep the size, 3 fit or fill.
        var fit = d.Scaling switch { 1 => Fit.Stretch, 2 => Fit.Centre, _ => d.Clip ? Fit.Fill : Fit.Inside }; return (Images.Wallpaper(Readable(d.Wall, Math.Max(w, h)), fit, rgb, w, h), stamp);
    }

    /// <summary>Apple's own wallpapers are HEIC, which only macOS can open. A JPEG copy is kept for as long as the wallpaper stays.</summary>
    string? Readable(string? file, int size)
    {
        if (file is null || Path.GetExtension(file).ToLowerInvariant() is ".jpg" or ".jpeg" or ".png") return file;
        Directory.CreateDirectory(_cache); var copy = Path.ChangeExtension(ArtFile(file + size), ".jpg"); if (File.Exists(copy)) return copy;
        return Command.Run("sips", ["-s", "format", "jpeg", "-Z", size.ToString(), file, "--out", copy], null, 60).Ok && File.Exists(copy) ? copy : null;
    }

    // ---- changing one icon ----

    /// <summary>Only real alias files. A symbolic link hands the change on to the app itself, and an app on the desktop is the app.</summary>
    public bool CanChange(DesktopIcon icon) => icon.Kind == IconKind.Shortcut && File.Exists(icon.Path) && new FileInfo(icon.Path).LinkTarget is null && Path.GetExtension(icon.Path) is not (".app" or ".webloc" or ".inetloc" or ".url") && IsAlias(icon.Path);
    static bool IsAlias(string path) { try { using var f = File.OpenRead(path); Span<byte> head = stackalloc byte[4]; return f.Read(head) == 4 && head.SequenceEqual("book"u8) || (Attribute(path, Info) is { Length: >= 10 } i && (i[8] & 0x80) != 0); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return false; } }

    // A custom icon lives in two extended attributes of the file. Saving both and writing them back restores it exactly.
    const string Info = "com.apple.FinderInfo", Fork = "com.apple.ResourceFork";
    [DllImport("libSystem.dylib", SetLastError = true)] static extern nint getxattr([MarshalAs(UnmanagedType.LPUTF8Str)] string path, [MarshalAs(UnmanagedType.LPUTF8Str)] string name, byte[]? value, nint size, uint position, int options);
    [DllImport("libSystem.dylib", SetLastError = true)] static extern int setxattr([MarshalAs(UnmanagedType.LPUTF8Str)] string path, [MarshalAs(UnmanagedType.LPUTF8Str)] string name, byte[] value, nint size, uint position, int options);
    [DllImport("libSystem.dylib", SetLastError = true)] static extern int removexattr([MarshalAs(UnmanagedType.LPUTF8Str)] string path, [MarshalAs(UnmanagedType.LPUTF8Str)] string name, int options);
    static byte[]? Attribute(string path, string name) { var n = getxattr(path, name, null, 0, 0, 0); if (n < 0) return null; var b = new byte[n]; return getxattr(path, name, b, n, 0, 0) == n ? b : null; }

    string KeepFile(string hash) => Path.Combine(Path.GetDirectoryName(_cache)!, "icons", "fork-" + hash + ".bin");

    /// <summary>The two attributes in short form. The big one goes to a file of its own, named after what is in it.</summary>
    string IIconSlot.Read(string path, bool keep) => Short(path, keep);
    string Short(string path, bool keep)
    {
        var info = Attribute(path, Info); var fork = Attribute(path, Fork); var hash = "";
        if (fork is not null) { hash = Convert.ToHexString(SHA256.HashData(fork))[..20].ToLowerInvariant(); if (keep && !File.Exists(KeepFile(hash))) { Directory.CreateDirectory(Path.GetDirectoryName(KeepFile(hash))!); File.WriteAllBytes(KeepFile(hash), fork); } }
        return (info is null ? "" : Convert.ToHexString(info)) + "/" + hash;
    }

    string IIconSlot.Set(string path, string png)
    {
        if (Java(SetIcon, path, png) != "true") throw new IOException("The icon was not changed."); return Short(path, false);
    }
    const string SetIcon = """
        ObjC.import('AppKit');
        function run(a) { var i = a[1] ? $.NSImage.alloc.initWithContentsOfFile(a[1]) : $(); return String($.NSWorkspace.sharedWorkspace.setIconForFileOptions(i, a[0], 0)); }
        """;

    void IIconSlot.Write(string path, string was)
    {
        var part = was.Split('/'); Java(SetIcon, path, ""); Put(path, Fork, part.Length > 1 && part[1].Length > 0 && File.Exists(KeepFile(part[1])) ? File.ReadAllBytes(KeepFile(part[1])) : null); Put(path, Info, part[0].Length > 0 ? Convert.FromHexString(part[0]) : null);
        if (Short(path, false) != was) throw new IOException("The icon was not put back.");
    }
    static void Put(string path, string name, byte[]? value) { if (value is null) removexattr(path, name, 0); else if (setxattr(path, name, value, value.Length, 0, 0) != 0) throw new IOException(name + " was not written."); }

    /// <summary>Forgets forks nobody needs any more.</summary>
    void IIconSlot.Done()
    {
        if (_icons.Any) return; var folder = Path.GetDirectoryName(KeepFile("x"))!; if (Directory.Exists(folder)) foreach (var f in Directory.GetFiles(folder, "fork-*.bin")) File.Delete(f);
    }
}
