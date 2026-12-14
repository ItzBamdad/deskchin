using Deskchin.Core;
using Deskchin.Render;
namespace Deskchin.Shared;

/// <summary>A rectangle in the same coordinates as the icons.</summary>
public readonly record struct Area(int Left, int Top, int Width, int Height)
{
    public bool Contains(int x, int y) => x >= Left && x < Left + Width && y >= Top && y < Top + Height;
}

/// <summary>One monitor: where it is, the grid icons sit on, and whether it is the main display.</summary>
/// <param name="Corner">Its top-left corner as the system numbers the screens, where the main display starts at 0, 0.</param>
public sealed record Screen(Grid Grid, Area Bounds, Spot Corner, bool Main);

/// <summary>What the desktop looked like at one moment. Screens go from left to right.</summary>
/// <param name="Flags">The system's own desktop settings. The two lowest-numbered ones below mean the same everywhere; the rest is the platform's business.</param>
public sealed record DesktopState(IReadOnlyList<DesktopIcon> Icons, IReadOnlyList<Screen> Screens, int IconSize, uint Flags)
{
    /// <summary>The system keeps icons sorted by itself, so nobody can place them.</summary>
    public const uint AutoArrangeFlag = 1;
    /// <summary>The system pulls icons onto its grid.</summary>
    public const uint SnapFlag = 4;

    /// <summary>Display scaling, 1.5 for 150 %.</summary>
    public double Scale { get; init; } = 1;
    /// <summary>This desktop only ever shows icons on its own grid, so nothing can sit between two cells.</summary>
    public bool FixedGrid { get; init; }
    public bool AutoArrange => (Flags & AutoArrangeFlag) != 0;
    public bool SnapToGrid => (Flags & SnapFlag) != 0;
    public int MainScreen => Math.Max(0, Screens.ToList().FindIndex(s => s.Main));

    /// <summary>The monitor an icon is on. One that got lost outside every monitor counts for the main display.</summary>
    public int ScreenOf(int x, int y) { for (var i = 0; i < Screens.Count; i++) if (Screens[i].Bounds.Contains(x, y)) return i; return MainScreen; }
}

public sealed record ChangeResult(int Done, int Refused, int Skipped);

/// <summary>The desktop cannot be read or changed right now, with the reason in the user's terms.</summary>
public sealed class DesktopException(Trouble why, string details = "") : Exception(details) { public Trouble Why { get; } = why; }
public enum Trouble
{
    /// <summary>The program that draws the desktop is not answering.</summary>
    NotShown,
    /// <summary>The system did not let Deskchin near the desktop.</summary>
    NoPermission,
    /// <summary>This desktop does not show icons at all.</summary>
    NoIcons,
    /// <summary>The program that draws the desktop is in the middle of something and cannot start again.</summary>
    Busy,
    Unknown,
}

/// <summary>One operating system's desktop. Everything above this line is the same on Windows, macOS and Linux.</summary>
public interface IDesktop
{
    DesktopState Read();
    /// <summary>The wallpaper as that monitor shows it. The stamp changes whenever the wallpaper does.</summary>
    (Picture Picture, string Stamp) Wallpaper(Screen on);
    Picture? Artwork(string path, int size);

    /// <summary>Moves icons and returns the ones that did not end up where they were sent.</summary>
    /// <param name="snap">True to let the system align icons to its grid, false for shapes, null to leave that setting alone.</param>
    IReadOnlyList<string> Move(IReadOnlyDictionary<string, Spot> spots, bool? snap);
    /// <summary>Puts positions and desktop settings back exactly as the snapshot has them.</summary>
    IReadOnlyList<string> Restore(Snapshot snapshot);

    IIconChanger Icons { get; }
    /// <summary>Runs slow work away from the window, on whatever kind of thread this system's desktop needs.</summary>
    Task<T> Run<T>(Func<T> work);
}

/// <summary>Swaps desktop icons for rendered ones and puts them back. The original of every icon is on disk before that icon is touched.</summary>
public interface IIconChanger
{
    bool Any { get; }
    bool IsChanged(string path);
    bool CanChange(DesktopIcon icon);
    /// <summary>True when changing this icon brings up the system's question for an administrator.</summary>
    bool NeedsAdmin(DesktopIcon icon);
    /// <summary>True when a changed icon cannot help but show up outside the desktop too.</summary>
    bool ShowsElsewhere(DesktopState state);
    /// <summary>The icon's own artwork, even while a rendered one is in its place.</summary>
    Picture? Original(string path);
    /// <param name="draw">Given an icon and its original artwork, returns what draws it in the new look at any size.</param>
    ChangeResult Apply(DesktopState state, Func<DesktopIcon, Picture, Func<int, Picture>> draw);
    ChangeResult Restore();
}
