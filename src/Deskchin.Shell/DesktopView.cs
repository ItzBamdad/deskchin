using System.IO;
using System.Runtime.InteropServices;
using Deskchin.Core;
using Deskchin.Render;
namespace Deskchin.Shell;

/// <summary>A rectangle in the same coordinates as the icons.</summary>
public readonly record struct Area(int Left, int Top, int Width, int Height)
{
    public bool Contains(int x, int y) => x >= Left && x < Left + Width && y >= Top && y < Top + Height;
}

/// <summary>One monitor: where it is, the grid icons sit on, and whether it is Windows' main display.</summary>
/// <param name="Corner">Its top-left corner as Windows numbers the screens, where the main display starts at 0, 0.</param>
public sealed record Screen(Grid Grid, Area Bounds, Spot Corner, bool Main);

/// <summary>What the desktop looked like at one moment. Screens go from left to right.</summary>
public sealed record DesktopState(IReadOnlyList<DesktopIcon> Icons, IReadOnlyList<Screen> Screens, int IconSize, uint Flags)
{
    /// <summary>Display scaling, 1.5 for 150 %.</summary>
    public double Scale { get; init; } = 1;
    public bool AutoArrange => (Flags & DesktopView.AutoArrangeFlag) != 0;
    public bool SnapToGrid => (Flags & DesktopView.SnapFlag) != 0;
    public int MainScreen => Math.Max(0, Screens.ToList().FindIndex(s => s.Main));

    /// <summary>The monitor an icon is on. One that got lost outside every monitor counts for the main display.</summary>
    public int ScreenOf(int x, int y) { for (var i = 0; i < Screens.Count; i++) if (Screens[i].Bounds.Contains(x, y)) return i; return MainScreen; }
}

/// <summary>
/// Talks to the desktop that Explorer is showing. Call it from the interface thread.
/// It reconnects every time, so an Explorer restart is harmless.
/// </summary>
public static class DesktopView
{
    internal const uint AutoArrangeFlag = 1, SnapFlag = 4;
    const uint FolderAttribute = 0x20000000, ParsingName = 0x80028000;
    static readonly Guid ShellItem = typeof(IShellItem).GUID;

    static IFolderView2 Connect(out IntPtr window)
    {
        var windows = (IShellWindows)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("9BA05972-F6A8-11CF-A442-00A0C90A8F39"))!)!;
        object location = 0; object? root = null;
        Native.Check(windows.FindWindowSW(ref location, ref root, 8, out _, 1, out var desktop));
        if (desktop is null) throw new InvalidOperationException("Explorer is not showing a desktop.");
        Guid browserService = new("4C96BE40-915C-11CF-99D3-00AA004AE837"), iid = typeof(IShellBrowser).GUID;
        Native.Check(((IServices)desktop).QueryService(ref browserService, ref iid, out var browser));
        Native.Check(((IShellBrowser)browser).QueryActiveShellView(out var view));
        Native.Check(((IShellView)view).GetWindow(out window));
        return (IFolderView2)view;
    }

    public static DesktopState Read()
    {
        var view = Connect(out var window);
        Native.Check(view.GetSpacing(out var cell)); Native.Check(view.GetCurrentFolderFlags(out var flags));
        if (view.GetViewModeAndIconSize(out _, out var iconSize) < 0 || iconSize < 16) iconSize = 48;
        var origin = new Point(); Native.ClientToScreen(window, ref origin);
        var icons = new List<DesktopIcon>();
        Each(view, (pidl, item, path) =>
        {
            view.GetItemPosition(pidl, out var p); item.GetAttributes(FolderAttribute, out var attributes);
            var kind = KindOf(path, (attributes & FolderAttribute) != 0);
            var icon = new DesktopIcon(path, Name(item, 0), path, kind, p.X, p.Y, kind == IconKind.Shortcut ? Shortcut.Target(path) : null);
            icons.Add(icon with { Category = Classifier.Classify(icon) });
        });
        var (screens, size) = Measure(Monitors(), origin, icons, Math.Max(cell.X, 1), Math.Max(cell.Y, 1), iconSize, Native.GetDpiForSystem());
        return new(icons, screens, size, flags) { Scale = Native.GetDpiForSystem() / 96.0 };
    }

    static List<MonitorInfo> Monitors()
    {
        var all = new List<MonitorInfo>();
        Native.EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (m, _, _, _) => { var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() }; if (Native.GetMonitorInfoW(m, ref info)) all.Add(info); return true; }, IntPtr.Zero);
        return all.Count > 0 ? all : throw new InvalidOperationException("Windows reports no monitor.");
    }

    /// <summary>Works out every monitor's grid from its work area and from where the icons already sit.</summary>
    /// <param name="origin">The desktop window's corner. With a monitor left of or above the main one it is negative.</param>
    internal static (List<Screen> Screens, int IconSize) Measure(IEnumerable<MonitorInfo> monitors, Point origin, IReadOnlyList<DesktopIcon> icons, int cw, int ch, int iconSize, int dpi)
    {
        var all = monitors.OrderBy(m => m.Monitor.Left).ThenBy(m => m.Monitor.Top).Select(m => (Info: m, Bounds: new Area(m.Monitor.Left - origin.X, m.Monitor.Top - origin.Y, m.Monitor.Right - m.Monitor.Left, m.Monitor.Bottom - m.Monitor.Top))).ToList();
        // Explorer indents each picture inside its cell. Read that from the icons: on an aligned desktop most of them agree.
        (int X, int Y)? Indent((MonitorInfo Info, Area Bounds) m)
        {
            var here = icons.Where(i => m.Bounds.Contains(i.X, i.Y)).ToList(); int left = m.Info.Work.Left - origin.X, top = m.Info.Work.Top - origin.Y;
            var best = here.GroupBy(i => (Mod(i.X - left, cw), Mod(i.Y - top, ch))).OrderByDescending(g => g.Count()).FirstOrDefault();
            return best is not null && best.Count() * 2 > here.Count ? best.Key : null;
        }
        var main = all.FirstOrDefault(m => (m.Info.Flags & 1) != 0, all[0]); var usual = Indent(main) ?? all.Select(Indent).FirstOrDefault(i => i is not null) ?? (Math.Max(0, (cw - iconSize) / 2), 2);
        // Windows may report the size before display scaling. The indent shows the real one.
        var scaled = iconSize * dpi / 96; if (Math.Abs(cw - 2 * usual.X - scaled) < Math.Abs(cw - 2 * usual.X - iconSize)) iconSize = scaled;
        return (all.Select(m =>
        {
            var (x, y) = icons.Count(i => m.Bounds.Contains(i.X, i.Y)) > 2 ? Indent(m) ?? usual : usual; var w = m.Info.Work;      // one or two icons say too little
            return new Screen(new Grid(w.Left - origin.X, w.Top - origin.Y, w.Right - w.Left, w.Bottom - w.Top, cw, ch, x, y), m.Bounds, new(m.Info.Monitor.Left, m.Info.Monitor.Top), (m.Info.Flags & 1) != 0);
        }).ToList(), iconSize);
    }

    static IconKind KindOf(string path, bool isFolder)
    {
        if (path.StartsWith("::", StringComparison.Ordinal)) return IconKind.System;
        return Path.GetExtension(path).ToLowerInvariant() switch
        {
            ".lnk" or ".url" => IconKind.Shortcut,
            ".zip" or ".cab" or ".7z" or ".rar" => IconKind.File,          // Windows calls archives folders
            _ => isFolder ? IconKind.Folder : IconKind.File,
        };
    }

    static int Mod(int a, int b) => ((a % b) + b) % b;

    static void Each(IFolderView2 view, Action<IntPtr, IShellItem, string> act)
    {
        Guid folderId = new("000214E6-0000-0000-C000-000000000046");
        Native.Check(view.GetFolder(ref folderId, out var folder)); Native.Check(view.ItemCount(2, out var count));
        for (var i = 0; i < count; i++)
        {
            if (view.Item(i, out var pidl) < 0) continue;
            try
            {
                var iid = ShellItem; if (Native.SHCreateItemWithParent(IntPtr.Zero, folder, pidl, ref iid, out var o) < 0) continue;
                var item = (IShellItem)o; if (Name(item, ParsingName) is { Length: > 0 } path) act(pidl, item, path);
            }
            finally { Marshal.FreeCoTaskMem(pidl); }
        }
    }

    static string Name(IShellItem item, uint kind)
    {
        if (item.GetDisplayName(kind, out var p) < 0) return "";
        var s = Marshal.PtrToStringUni(p) ?? ""; Marshal.FreeCoTaskMem(p); return s;
    }

    /// <summary>Moves icons and returns the ones that did not end up where they were sent.</summary>
    /// <param name="snap">True to let Windows align icons to its grid, false for shapes, null to leave that setting alone.</param>
    public static IReadOnlyList<string> Move(IReadOnlyDictionary<string, Spot> spots, bool? snap)
    {
        if (spots.Count == 0) return [];
        var view = Connect(out _); uint mask = AutoArrangeFlag, flags = 0;
        if (snap is { } s) { mask |= SnapFlag; if (s) flags |= SnapFlag; }
        Native.Check(view.SetCurrentFolderFlags(mask, flags)); Place(view, spots);
        view.GetSpacing(out var cell);
        return Misplaced(view, spots, Math.Max(2, Math.Min(cell.X, cell.Y) / 2));                       // Windows may nudge an icon onto its own grid, which is fine
    }

    /// <summary>Puts positions and the two desktop settings back exactly as the snapshot has them.</summary>
    public static IReadOnlyList<string> Restore(Snapshot snapshot)
    {
        var view = Connect(out _);
        Native.Check(view.SetCurrentFolderFlags(AutoArrangeFlag | SnapFlag, snapshot.ViewFlags & SnapFlag));
        Place(view, snapshot.Spots); var lost = Misplaced(view, snapshot.Spots, 2);
        if ((snapshot.ViewFlags & AutoArrangeFlag) != 0) Native.Check(view.SetCurrentFolderFlags(AutoArrangeFlag, AutoArrangeFlag));
        return lost;
    }

    static void Place(IFolderView2 view, IReadOnlyDictionary<string, Spot> spots)
    {
        var pidls = new List<IntPtr>(); var points = new List<Point>();
        try
        {
            Guid folderId = new("000214E6-0000-0000-C000-000000000046");
            Native.Check(view.GetFolder(ref folderId, out var folder)); Native.Check(view.ItemCount(2, out var count));
            for (var i = 0; i < count; i++)
            {
                if (view.Item(i, out var pidl) < 0) continue;
                var iid = ShellItem; var known = Native.SHCreateItemWithParent(IntPtr.Zero, folder, pidl, ref iid, out var o) >= 0;
                if (known && spots.TryGetValue(Name((IShellItem)o, ParsingName), out var s)) { pidls.Add(pidl); points.Add(new Point { X = s.X, Y = s.Y }); }
                else Marshal.FreeCoTaskMem(pidl);
            }
            if (pidls.Count > 0) Native.Check(view.SelectAndPositionItems((uint)pidls.Count, [.. pidls], [.. points], 0x80));      // SVSI_POSITIONITEM
        }
        finally { foreach (var p in pidls) Marshal.FreeCoTaskMem(p); }
    }

    static List<string> Misplaced(IFolderView2 view, IReadOnlyDictionary<string, Spot> spots, int slack)
    {
        var lost = new List<string>();
        Each(view, (pidl, _, path) =>
        {
            if (!spots.TryGetValue(path, out var s)) return;
            if (view.GetItemPosition(pidl, out var p) < 0 || Math.Abs(p.X - s.X) > slack || Math.Abs(p.Y - s.Y) > slack) lost.Add(path);
        });
        return lost;
    }

    /// <summary>The icon's artwork, without the shortcut arrow. Ask for the desktop's own size to see exactly what Explorer shows.</summary>
    public static Picture? Artwork(string path, int size = 256)
    {
        var iid = ShellItem; if (Native.SHCreateItemFromParsingName(path, IntPtr.Zero, ref iid, out var item) < 0) return null;
        if (((IShellItemImageFactory)item).GetImage(new Size { Cx = size, Cy = size }, 4, out var bitmap) < 0) return null;             // SIIGBF_ICONONLY
        try { return FromBitmap(bitmap); } finally { Native.DeleteObject(bitmap); }
    }

    /// <summary>Artwork straight from a resource such as "imageres.dll,-55".</summary>
    internal static Picture? Extract(string location, int size = 256)
    {
        var (file, index) = Shortcut.Split(Environment.ExpandEnvironmentVariables(location));
        if (Native.SHDefExtractIconW(file, index, 0, out var icon, IntPtr.Zero, (uint)size) != 0 || icon == IntPtr.Zero) return null;
        try
        {
            if (!Native.GetIconInfo(icon, out var info)) return null;
            try { return info.Color == IntPtr.Zero ? null : FromBitmap(info.Color); }
            finally { Native.DeleteObject(info.Color); Native.DeleteObject(info.Mask); }
        }
        finally { Native.DestroyIcon(icon); }
    }

    static Picture? FromBitmap(IntPtr bitmap)
    {
        if (Native.GetObjectW(bitmap, Marshal.SizeOf<Bitmap>(), out var b) == 0 || b.Width <= 0 || b.Height == 0) return null;
        var h = Math.Abs(b.Height); var info = new BitmapInfo { Size = 40, Width = b.Width, Height = -h, Planes = 1, BitCount = 32 };
        var px = new byte[b.Width * h * 4]; var dc = Native.GetDC(IntPtr.Zero);
        try { return Native.GetDIBits(dc, bitmap, 0, (uint)h, px, ref info, 0) == 0 ? null : Picture.FromShell(b.Width, h, px); }
        finally { _ = Native.ReleaseDC(IntPtr.Zero, dc); }
    }
}
