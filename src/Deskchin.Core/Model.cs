namespace Deskchin.Core;

/// <summary>What Deskchin recognises by itself. The order is the order groups appear in a layout until the user changes it.</summary>
public enum Category { System, Browser, Ai, Chat, Office, Development, Engineering, Creative, Media, Games, Tools, Folders, Documents, Pictures, Recordings, Projects, Archives, Files, Other }

public enum IconKind { System, Shortcut, Folder, File }

/// <summary>One icon on the desktop. X and Y are the top-left of its picture, in desktop pixels.</summary>
public sealed record DesktopIcon(string Id, string Name, string Path, IconKind Kind, int X, int Y, string? Target = null)
{
    readonly string? _group; readonly int? _rank;
    public Category Category { get; init; } = Category.Other;
    /// <summary>The group the icon is arranged with: a category's name, or the id of a group the user made.</summary>
    public string Group { get => _group ?? Category.ToString(); init => _group = value; }
    /// <summary>Where that group comes in the order of groups.</summary>
    public int Rank { get => _rank ?? (int)Category; init => _rank = value; }
    public bool Pinned { get; init; }
}

public readonly record struct Spot(int X, int Y);

/// <summary>
/// The grid the desktop uses on one monitor. Each cell is CellWidth x CellHeight;
/// an icon's picture sits OffsetX, OffsetY inside its cell.
/// </summary>
public sealed record Grid(int Left, int Top, int Width, int Height, int CellWidth, int CellHeight, int OffsetX, int OffsetY)
{
    public int Columns => Math.Max(1, Width / CellWidth);
    public int Rows => Math.Max(1, Height / CellHeight);
    public int Capacity => Columns * Rows;
    public Spot At(int column, int row) => new(Left + column * CellWidth + OffsetX, Top + row * CellHeight + OffsetY);

    /// <summary>True when the whole cell around this picture position is inside the monitor's work area.</summary>
    public bool Contains(Spot s) =>
        s.X - OffsetX >= Left && s.Y - OffsetY >= Top &&
        s.X - OffsetX + CellWidth <= Left + Width && s.Y - OffsetY + CellHeight <= Top + Height;

    public bool Overlap(Spot a, Spot b) => Math.Abs(a.X - b.X) < CellWidth && Math.Abs(a.Y - b.Y) < CellHeight;

    /// <summary>The cell a picture at this position belongs to.</summary>
    public (int Column, int Row) CellOf(Spot s) => (
        Math.Clamp((int)Math.Round((s.X - OffsetX - Left) / (double)CellWidth), 0, Columns - 1),
        Math.Clamp((int)Math.Round((s.Y - OffsetY - Top) / (double)CellHeight), 0, Rows - 1));
    public Spot Snap(Spot s) { var (c, r) = CellOf(s); return At(c, r); }

    public Spot Clamp(double x, double y) => new(
        (int)Math.Round(Math.Clamp(x, Left + OffsetX, Math.Max(Left, Left + Width - CellWidth) + OffsetX)),
        (int)Math.Round(Math.Clamp(y, Top + OffsetY, Math.Max(Top, Top + Height - CellHeight) + OffsetY)));
}
