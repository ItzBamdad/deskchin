using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Deskchin.Core;
using Deskchin.Shared;
namespace Deskchin.Ui;

/// <summary>Lies over the desktop map in the layout maker. Areas are drawn, moved and resized on it, cell by cell.</summary>
sealed class AreaCanvas : Control
{
    [Flags] enum Grip { None = 0, Left = 1, Top = 2, Right = 4, Bottom = 8, Move = 16, Draw = 32 }
    const double Reach = 9;

    DesktopMap _map = null!; Stage _stage = null!; Grip _grip; (int Screen, int Column, int Row) _start; (int Column, int Row, int Columns, int Rows) _was; PresetArea? _ghost;
    public List<PresetArea> Areas { get; private set; } = [];
    public int Selected { get; private set; } = -1;
    /// <summary>The monitor touched last. Ready-made areas are added there.</summary>
    public int Screen { get; set; }
    public event Action? Changed;

    public AreaCanvas() { Focusable = true; FocusAdorner = null; FlowDirection = FlowDirection.LeftToRight; }

    public void Edit(DesktopMap map, Stage stage, IEnumerable<PresetArea> areas) { _map = map; _stage = stage; Areas = areas.ToList(); Selected = Areas.Count - 1; Screen = Selected >= 0 ? Areas[Selected].Screen : stage.Main; _ghost = null; _grip = Grip.None; InvalidateVisual(); }
    public void Select(int n) { Selected = n; if (n >= 0) Screen = Areas[n].Screen; InvalidateVisual(); Changed?.Invoke(); }
    public void Add(PresetArea a) { Areas.Add(a); Select(Areas.Count - 1); }
    public void Replace(PresetArea a) { if (Selected < 0) return; Areas[Selected] = a; Screen = a.Screen; InvalidateVisual(); Changed?.Invoke(); }
    public void Remove() { if (Selected < 0) return; Areas.RemoveAt(Selected); Select(Math.Min(Selected, Areas.Count - 1)); }

    Rect RectOf(PresetArea a) { var (c, r, w, h) = a.Cells(_stage.Grids[a.Screen]); return _map.CellsOnMap(a.Screen, c, r, w, h); }

    public override void Render(DrawingContext dc)
    {
        dc.FillRectangle(Brushes.Transparent, new(Bounds.Size)); if (_stage is null || Bounds.Width < 1) return;
        for (var i = 0; i < Areas.Count; i++) if (i != Selected) Draw(Areas[i], i, false);
        if (Selected >= 0) Draw(Areas[Selected], Selected, true); if (_ghost is { } g) Draw(g, -1, true);

        void Draw(PresetArea a, int n, bool on)
        {
            var r = RectOf(a); if (r.Width < 3 || r.Height < 3) return; r = r.Deflate(1); static IBrush White(byte alpha) => new ImmutableSolidColorBrush(Color.FromArgb(alpha, 255, 255, 255)); var dark = new ImmutableSolidColorBrush(Color.FromArgb(150, 12, 18, 36));
            dc.DrawRectangle(White(on ? (byte)56 : (byte)28), new Pen(dark, on ? 5 : 3), r, 7, 7); dc.DrawRectangle(null, new Pen(White(on ? (byte)255 : (byte)190), on ? 2.4 : 1.2), r, 7, 7);
            if (n < 0) return;
            var t = new FormattedText(Text.N(n + 1), CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface((FontFamily)Application.Current!.Resources["FontBody"]!, FontStyle.Normal, FontWeight.SemiBold), 11.5, new ImmutableSolidColorBrush(Color.FromRgb(0x1B, 0x24, 0x40)));
            var c = new Point(r.Left + r.Width / 2, Math.Min(r.Bottom, Bounds.Height - 10)); dc.DrawEllipse(Brushes.White, new Pen(dark, 1), c, 9.5, 9.5); dc.DrawText(t, new(c.X - t.Width / 2, c.Y - t.Height / 2));
        }
    }

    (int Area, Grip Grip) Under(Point p)
    {
        foreach (var i in Enumerable.Range(0, Areas.Count).Reverse().OrderByDescending(i => i == Selected))
        {
            var r = RectOf(Areas[i]); if (r.Width < 1 || !r.Inflate(Reach / 2).Contains(p)) continue;
            double x = Math.Min(Reach, r.Width / 3), y = Math.Min(Reach, r.Height / 3);                 // a one-cell area still needs a middle to grab
            var g = (p.X < r.Left + x ? Grip.Left : p.X > r.Right - x ? Grip.Right : Grip.None) | (p.Y < r.Top + y ? Grip.Top : p.Y > r.Bottom - y ? Grip.Bottom : Grip.None); return (i, g == Grip.None ? Grip.Move : g);
        }
        return (-1, Grip.Draw);
    }

    static readonly Cursor All = new(StandardCursorType.SizeAll), Across = new(StandardCursorType.SizeWestEast), Along = new(StandardCursorType.SizeNorthSouth), Falling = new(StandardCursorType.TopLeftCorner), Rising = new(StandardCursorType.TopRightCorner), Cross = new(StandardCursorType.Cross);

    protected override void OnPointerPressed(PointerPressedEventArgs e) { base.OnPointerPressed(e); if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return; Focus(); e.Pointer.Capture(this); Down(e.GetPosition(this)); e.Handled = true; }
    protected override void OnPointerReleased(PointerReleasedEventArgs e) { base.OnPointerReleased(e); if (_grip == Grip.None) return; Up(); e.Pointer.Capture(null); }
    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e) { base.OnPointerCaptureLost(e); _grip = Grip.None; if (_ghost is null) return; _ghost = null; InvalidateVisual(); }      // another window took the mouse: forget the half-drawn area
    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e); var p = e.GetPosition(this); if (_stage is null) return; if (_grip != Grip.None) { Drag(p); return; }
        Cursor = Under(p).Grip switch { Grip.Move => All, Grip.Left or Grip.Right => Across, Grip.Top or Grip.Bottom => Along, Grip.Left | Grip.Top or Grip.Right | Grip.Bottom => Falling, Grip.Draw => Cross, _ => Rising };
    }

    internal void Down(Point p)
    {
        var (n, grip) = Under(p); _start = _map.CellAt(p); Screen = _start.Screen; _grip = grip;
        if (n >= 0) { Select(n); _was = Areas[n].Cells(_stage.Grids[Areas[n].Screen]); } else Select(-1);
    }

    internal void Drag(Point p)
    {
        if (_grip == Grip.Draw)
        {
            var (_, c, r) = _map.CellAt(p, _start.Screen); if (_ghost is null && c == _start.Column && r == _start.Row) return;
            _ghost = PresetArea.Of(_start.Screen, _stage.Grids[_start.Screen], Math.Min(c, _start.Column), Math.Min(r, _start.Row), Math.Abs(c - _start.Column) + 1, Math.Abs(r - _start.Row) + 1); InvalidateVisual(); return;
        }
        if (Selected < 0) return; var area = Areas[Selected];
        if (_grip == Grip.Move)
        {
            var to = _map.CellAt(p); var g = _stage.Grids[to.Screen]; int w = Math.Min(_was.Columns, g.Columns), h = Math.Min(_was.Rows, g.Rows);
            Put(area, to.Screen, Math.Clamp(to.Column - (_start.Column - _was.Column), 0, g.Columns - w), Math.Clamp(to.Row - (_start.Row - _was.Row), 0, g.Rows - h), w, h);
        }
        else
        {
            var (_, c, r) = _map.CellAt(p, area.Screen); int left = _was.Column, top = _was.Row, right = left + _was.Columns - 1, bottom = top + _was.Rows - 1;
            if (_grip.HasFlag(Grip.Left)) left = Math.Min(c, right); if (_grip.HasFlag(Grip.Right)) right = Math.Max(c, left); if (_grip.HasFlag(Grip.Top)) top = Math.Min(r, bottom); if (_grip.HasFlag(Grip.Bottom)) bottom = Math.Max(r, top);
            Put(area, area.Screen, left, top, right - left + 1, bottom - top + 1);
        }
    }

    void Put(PresetArea a, int screen, int column, int row, int columns, int rows)
    {
        if (screen == a.Screen && a.Cells(_stage.Grids[screen]) == (column, row, columns, rows)) return;
        Replace(PresetArea.Of(screen, _stage.Grids[screen], column, row, columns, rows) with { Groups = a.Groups, Fill = a.Fill });
    }

    internal void Up() { _grip = Grip.None; if (_ghost is { } g) { _ghost = null; Add(g); } InvalidateVisual(); }

    protected override void OnKeyDown(KeyEventArgs e) { base.OnKeyDown(e); if (Press(e.Key, e.KeyModifiers == KeyModifiers.Shift)) e.Handled = true; }
    /// <returns>True when the key did something here.</returns>
    internal bool Press(Key key, bool resize)
    {
        if (Areas.Count == 0) return false;
        if (key is Key.Space or Key.Enter) Select((Selected + 1) % Areas.Count);
        else if (key is Key.Delete or Key.Back) Remove();
        else if (Selected >= 0 && key is Key.Left or Key.Right or Key.Up or Key.Down)
        {
            var a = Areas[Selected]; var g = _stage.Grids[a.Screen]; var (c, r, w, h) = a.Cells(g); var (dx, dy) = key switch { Key.Left => (-1, 0), Key.Right => (1, 0), Key.Up => (0, -1), _ => (0, 1) };
            if (resize) { w = Math.Clamp(w + dx, 1, g.Columns - c); h = Math.Clamp(h + dy, 1, g.Rows - r); }
            else if (c + dx < 0 && a.Screen > 0) { g = _stage.Grids[a.Screen - 1]; Put(a, a.Screen - 1, g.Columns - Math.Min(w, g.Columns), Math.Min(r, g.Rows - 1), Math.Min(w, g.Columns), Math.Min(h, g.Rows - Math.Min(r, g.Rows - 1))); return true; }
            else if (c + w + dx > g.Columns && a.Screen < _stage.Screens.Count - 1) { g = _stage.Grids[a.Screen + 1]; Put(a, a.Screen + 1, 0, Math.Min(r, g.Rows - 1), Math.Min(w, g.Columns), Math.Min(h, g.Rows - Math.Min(r, g.Rows - 1))); return true; }
            else { c = Math.Clamp(c + dx, 0, g.Columns - w); r = Math.Clamp(r + dy, 0, g.Rows - h); }
            Put(a, a.Screen, c, r, w, h);
        }
        else return false;
        return true;
    }
    protected override AutomationPeer OnCreateAutomationPeer() { AutomationProperties.SetName(this, Text.MakerName); return new ControlAutomationPeer(this); }
}
