using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Media.Immutable;
using Deskchin.Core;
using Deskchin.Render;
using Deskchin.Shared;
namespace Deskchin.Ui;

/// <summary>
/// The user's desktop in miniature: their wallpaper, their icons, at true proportions. As a layout thumbnail it draws
/// plain tiles; as the preview it draws the real icons, which can be pinned and regrouped.
/// </summary>
sealed class DesktopMap : Control
{
    /// <summary>The user asked the system for less movement on screen.</summary>
    public static bool LessMotion { get; set; }
    /// <summary>0 is today's desktop, 1 is the planned one.</summary>
    public double Progress { get => _progress; set { _progress = value; InvalidateVisual(); } }
    double _progress = 1; int _run;

    const double Stagger = .7;
    readonly Geometry _tile = Squircle();
    static readonly ConditionalWeakTable<Picture, Picture> Smaller = [];
    static readonly IBrush Hot = new ImmutableLinearGradientBrush([new(0, Color.FromRgb(0xFF, 0x9F, 0x5E)), new(1, Color.FromRgb(0xFF, 0x5A, 0x12))], startPoint: RelativePoint.TopLeft, endPoint: new(0, 1, RelativeUnit.Relative)), Light = new ImmutableSolidColorBrush(Color.FromArgb(0xE6, 255, 255, 255)), Smoke = new ImmutableSolidColorBrush(Color.FromArgb(0xE6, 0xB9, 0xBE, 0xC8));
    static readonly IBrush Shade = new ImmutableSolidColorBrush(Color.FromArgb(0x40, 6, 12, 30)), Bar = new ImmutableSolidColorBrush(Color.FromArgb(0x59, 255, 255, 255)), DarkBar = new ImmutableSolidColorBrush(Color.FromArgb(0x8C, 20, 21, 25)), Ink = new ImmutableSolidColorBrush(Color.FromRgb(0x1B, 0x24, 0x40));

    Desk? _desk; Stage? _stage; IReadOnlyDictionary<string, Spot> _from = new Dictionary<string, Spot>(), _to = new Dictionary<string, Spot>(); readonly Dictionary<string, Bitmap?> _images = [];
    IReadOnlyList<Picture> _walls = []; int _iconSize;
    IconLook _theme; int _hover = -1, _focus = -1;

    public bool Live { get; init; }
    /// <summary>Shows the real icons, but something on top of it handles the mouse and keyboard.</summary>
    public bool Passive { get; init; }
    public event Action<DesktopIcon>? PinToggled;
    /// <summary>The chosen group, or null for "let Deskchin decide".</summary>
    public event Action<DesktopIcon, string?>? Regrouped;

    public DesktopMap() { FlowDirection = FlowDirection.LeftToRight; RenderOptions.SetBitmapInterpolationMode(this, BitmapInterpolationMode.HighQuality); ToolTip.SetShowDelay(this, 250); }

    /// <param name="look">Draw the icons restyled in this look, or null for their own.</param>
    public void Show(Desk desk, Stage stage, IReadOnlyDictionary<string, Spot> to, IconLook theme, IconLook? look, bool play)
    {
        _desk = desk; _stage = stage; _from = Desk.Places(stage.Icons); _to = to; _theme = theme; _iconSize = desk.State.IconSize; _walls = Live ? desk.Walls : desk.Walls.Select(Small).ToList(); _images.Clear();
        if (Live) { Focusable = !Passive; AutomationProperties.SetName(this, Text.MapName); foreach (var i in stage.Icons) _images[i.Id] = (look is { } l ? desk.Image(i, to[i.Id], l, 96, stage) : desk.Image(i.Id)).Shown(); }
        if (play) Play(); else { _run++; Progress = 1; }
        InvalidateMeasure(); InvalidateVisual();
    }

    /// <summary>Thumbnails do not need the whole wallpaper.</summary>
    static Picture Small(Picture wall) => Smaller.GetValue(wall, w => w.Width <= 640 ? w : w.Resize(640, Math.Max(1, 640 * w.Height / w.Width)));

    public void Play()
    {
        var run = ++_run; if (LessMotion || TopLevel.GetTopLevel(this) is not { } top) { Progress = 1; return; }
        TimeSpan? start = null; Progress = 0; top.RequestAnimationFrame(Step);
        void Step(TimeSpan now) { if (run != _run) return; start ??= now; Progress = Math.Min(1, (now - start.Value).TotalMilliseconds / (Live ? 1200 : 950)); if (Progress < 1) top.RequestAnimationFrame(Step); }
    }

    double Ratio => _stage is { } s ? (double)s.Bounds.Height / s.Bounds.Width : .5625;
    protected override Size MeasureOverride(Size room)
    {
        var w = double.IsInfinity(room.Width) ? room.Height / Ratio : room.Width; if (w * Ratio > room.Height) w = room.Height / Ratio; return new(w, w * Ratio);
    }
    protected override Size ArrangeOverride(Size s) { var w = Math.Min(s.Width, s.Height / Ratio); return new(w, w * Ratio); }

    double Scale => _stage is { } s ? Bounds.Width / s.Bounds.Width : 1;
    /// <summary>A monitor's place on the map. With several there is a thin gap between them.</summary>
    Rect OnMap(Area a) { var b = _stage!.Bounds; var r = new Rect((a.Left - b.Left) * Scale, (a.Top - b.Top) * Scale, a.Width * Scale, a.Height * Scale); if (_stage.Screens.Count > 1) r = r.Deflate(2); return r; }
    /// <summary>A square of cells on one monitor, as the layout maker draws it.</summary>
    public Rect CellsOnMap(int screen, int column, int row, int columns, int rows) { var g = _stage!.Grids[screen]; var r = OnMap(new(g.Left + column * g.CellWidth, g.Top + row * g.CellHeight, columns * g.CellWidth, rows * g.CellHeight)); return r.Intersect(OnMap(_stage.Screens[screen].Bounds)); }
    /// <summary>The cell under a point on the map. Points between monitors belong to the nearest one.</summary>
    public (int Screen, int Column, int Row) CellAt(Point p, int? keepTo = null)
    {
        var b = _stage!.Bounds; double x = p.X / Scale + b.Left, y = p.Y / Scale + b.Top;
        double Away(Area a) => Math.Max(0, Math.Max(a.Left - x, x - a.Left - a.Width)) + Math.Max(0, Math.Max(a.Top - y, y - a.Top - a.Height));
        var n = keepTo ?? Enumerable.Range(0, _stage.Screens.Count).MinBy(i => Away(_stage.Screens[i].Bounds)); var g = _stage.Grids[n];
        return (n, Math.Clamp((int)Math.Floor((x - g.Left) / g.CellWidth), 0, g.Columns - 1), Math.Clamp((int)Math.Floor((y - g.Top) / g.CellHeight), 0, g.Rows - 1));
    }
    /// <summary>Icons are drawn a little larger than life, or nobody could recognise them at this size.</summary>
    double Side => _iconSize * Scale * (Live ? 1.3 : 1.12);

    Point Centre(string id, int order, int count, out bool flying)
    {
        Spot a = _from.TryGetValue(id, out var f) ? f : _to[id], b = _to[id]; var start = Stagger * order / Math.Max(1, count); var t = Math.Clamp(Progress * (1 + Stagger) - start, 0, 1);
        flying = t > 0 && t < 1 && a != b; t = 1 - Math.Pow(1 - t, 3); var half = _iconSize / 2.0; Point p = Place(a), q = Place(b); return new(p.X + (q.X - p.X) * t, p.Y + (q.Y - p.Y) * t);

        Point Place(Spot s)                                                              // enlarged icons must not be cut off at their monitor's rim
        {
            var all = _stage!.Bounds; var r = OnMap(_stage.Screens[_stage.ScreenOf(s)].Bounds); var edge = Side / 2 + Math.Min(3, Side * .2); double x = (s.X + half - all.Left) * Scale, y = (s.Y + half - all.Top) * Scale;
            return new(Math.Clamp(x, r.Left + edge, Math.Max(r.Left + edge, r.Right - edge)), Math.Clamp(y, r.Top + edge, Math.Max(r.Top + edge, r.Bottom - edge)));
        }
    }

    public override void Render(DrawingContext dc)
    {
        if (_desk is not { } desk || _stage is not { } stage || Bounds.Width < 1) return;
        var radius = (Live ? 18.0 : 14.0) / (stage.Screens.Count > 1 ? 1.5 : 1); var icons = stage.Icons; var side = Side; var rim = new ImmutablePen(0x66FFFFFF);
        for (var n = 0; n < stage.Screens.Count; n++)
        {
            var r = OnMap(stage.Screens[n].Bounds); var work = OnMap(new(stage.Grids[n].Left, stage.Grids[n].Top, stage.Grids[n].Width, stage.Grids[n].Height)); if (stage.Screens.Count > 1) work = work.Inflate(2);
            using (dc.PushClip(new RoundedRect(r, radius)))
            {
                if (_walls[stage.Source[n]].Shown() is { } wall) dc.DrawImage(wall, new(wall.Size), r);
                work = work.Intersect(r); var bar = _theme == IconLook.Glass ? Bar : DarkBar;                    // whatever is outside the work area is a bar, panel or dock
                foreach (var b in new Rect[] { new(r.X, r.Y, r.Width, work.Y - r.Y), new(r.X, work.Bottom, r.Width, r.Bottom - work.Bottom), new(r.X, work.Y, work.X - r.X, work.Height), new(work.Right, work.Y, r.Right - work.Right, work.Height) }) if (b is { Width: > .5, Height: > .5 }) dc.FillRectangle(bar, b);
            }
            dc.DrawRectangle(null, rim, new RoundedRect(r.Deflate(.5), radius));
        }

        for (var pass = 0; pass < 2; pass++)                                                                  // moving icons fly over the ones at rest
            for (var i = 0; i < icons.Count; i++)
            {
                var c = Centre(icons[i].Id, i, icons.Count, out var flying); if (flying != (pass == 1)) continue;
                if (Live && _images.GetValueOrDefault(icons[i].Id) is { } image) dc.DrawImage(image, new(image.Size), new(c.X - side / 2, c.Y - side / 2, side, side));
                else { Put(dc, c.X, c.Y + side * .06, side, Shade, null); Put(dc, c.X, c.Y, side, flying ? Hot : _theme == IconLook.Glass ? Light : Smoke, null); }
                if (Live && icons[i].Pinned) { var p = new Point(c.X + side * .42, c.Y - side * .42); dc.DrawEllipse(Brushes.White, null, p, side * .2, side * .2); dc.DrawEllipse(Ink, null, p, side * .1, side * .1); }
                if (Live && (i == _hover || i == _focus && IsFocused)) Put(dc, c.X, c.Y, side * 1.22, null, Brushes.White, 2);
            }
    }

    void Put(DrawingContext dc, double x, double y, double side, IBrush? fill, IBrush? line, double thick = 0)
    {
        using (dc.PushTransform(new Matrix(side / 2, 0, 0, side / 2, x, y))) dc.DrawGeometry(fill, line is null ? null : new Pen(line, thick / (side / 2)), _tile);
    }

    static Geometry Squircle()
    {
        var g = new StreamGeometry(); using (var c = g.Open())
        {
            for (var i = 0; i <= 48; i++)
            {
                var a = i * Math.PI / 24; double x = Math.Cos(a), y = Math.Sin(a); var p = new Point(Math.Sign(x) * Math.Pow(Math.Abs(x), .4), Math.Sign(y) * Math.Pow(Math.Abs(y), .4));
                if (i == 0) c.BeginFigure(p, true); else c.LineTo(p);
            }
            c.EndFigure(true);
        }
        return g;
    }

    // ---- choosing an icon, by mouse or keyboard ----
    int At(Point p)
    {
        if (!Live || Passive || _stage is null) return -1; var icons = _stage.Icons; var reach = Side * .65;
        for (var i = icons.Count - 1; i >= 0; i--) { var c = Centre(icons[i].Id, i, icons.Count, out _); if (Math.Abs(c.X - p.X) <= reach && Math.Abs(c.Y - p.Y) <= reach) return i; }
        return -1;
    }

    static readonly Cursor Hand = new(StandardCursorType.Hand);
    void Hover(int i)
    {
        if (i == _hover) return; _hover = i; Cursor = i >= 0 ? Hand : null; ToolTip.SetIsOpen(this, false); ToolTip.SetTip(this, i >= 0 ? Describe(_stage!.Icons[i]) : null); InvalidateVisual();
    }
    string Describe(DesktopIcon i) => $"{i.Name}\n{_desk!.NameOf(i.Group)}" + (i.Pinned ? (Text.Fa ? "، " : ", ") + Text.Pinned : "");

    protected override void OnPointerMoved(PointerEventArgs e) { base.OnPointerMoved(e); Hover(At(e.GetPosition(this))); }
    protected override void OnPointerExited(PointerEventArgs e) { base.OnPointerExited(e); Hover(-1); }
    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e); if (At(e.GetPosition(this)) is not (>= 0 and var i)) return; e.Handled = true;
        // On a Mac, Ctrl and a click is a right click.
        if (e.InitialPressMouseButton == MouseButton.Right || OperatingSystem.IsMacOS() && e.KeyModifiers == KeyModifiers.Control) OpenMenu(_stage!.Icons[i], true); else if (e.InitialPressMouseButton == MouseButton.Left) { _focus = i; Focus(); PinToggled?.Invoke(_stage!.Icons[i]); }
    }
    protected override void OnGotFocus(FocusChangedEventArgs e) { base.OnGotFocus(e); if (_focus < 0 && Live) _focus = 0; InvalidateVisual(); }
    protected override void OnLostFocus(FocusChangedEventArgs e) { base.OnLostFocus(e); InvalidateVisual(); }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (!Live || Passive || _stage is not { Icons: { Count: > 0 } icons }) return; _focus = Math.Clamp(_focus, 0, icons.Count - 1);
        if (e.Key is Key.Left or Key.Right or Key.Up or Key.Down) { _focus = Next(icons, e.Key); Announce(icons[_focus]); InvalidateVisual(); }
        else if (e.Key is Key.Space or Key.Enter) PinToggled?.Invoke(icons[_focus]);
        else if (e.Key == Key.Apps || e.Key == Key.F10 && e.KeyModifiers == KeyModifiers.Shift) OpenMenu(icons[_focus], false);
        else return;
        e.Handled = true;
    }

    int Next(IReadOnlyList<DesktopIcon> icons, Key key)
    {
        var here = Centre(icons[_focus].Id, _focus, icons.Count, out _); var best = _focus; var near = double.MaxValue;
        for (var i = 0; i < icons.Count; i++)
        {
            var d = Centre(icons[i].Id, i, icons.Count, out _) - here; var (ahead, aside) = key switch { Key.Right => (d.X, d.Y), Key.Left => (-d.X, d.Y), Key.Down => (d.Y, d.X), _ => (-d.Y, d.X) };
            if (ahead > 1 && ahead + Math.Abs(aside) * 2.5 < near) { near = ahead + Math.Abs(aside) * 2.5; best = i; }
        }
        return best;
    }
    void Announce(DesktopIcon i) => AutomationProperties.SetHelpText(this, Describe(i));
    protected override AutomationPeer OnCreateAutomationPeer() => new ControlAutomationPeer(this);

    internal ContextMenu? LastMenu { get; private set; }
    void OpenMenu(DesktopIcon icon, bool atMouse)
    {
        var menu = new ContextMenu { FlowDirection = Text.Fa ? FlowDirection.RightToLeft : FlowDirection.LeftToRight, Placement = atMouse ? PlacementMode.Pointer : PlacementMode.Center };
        GroupMenu.Add(menu, icon.Pinned ? Text.Unpin : Text.PinIt, false, () => PinToggled?.Invoke(icon)); menu.Items.Add(new Separator());
        GroupMenu.Fill(menu, _desk!, icon, g => Regrouped?.Invoke(icon, g));
        LastMenu = menu; menu.Open(this);
    }
}
