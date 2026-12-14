using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Deskchin.Core;
using Deskchin.Render;
using Deskchin.Shared;
using Deskchin.Shell;
namespace Deskchin.App;

/// <summary>
/// The user's desktop in miniature: their wallpaper, their icons, at true proportions. As a layout thumbnail it draws
/// plain tiles; as the preview it draws the real icons, which can be pinned and regrouped.
/// </summary>
sealed class DesktopMap : FrameworkElement
{
    public static readonly DependencyProperty ProgressProperty = DependencyProperty.Register(nameof(Progress), typeof(double), typeof(DesktopMap), new FrameworkPropertyMetadata(1.0, FrameworkPropertyMetadataOptions.AffectsRender));
    /// <summary>0 is today's desktop, 1 is the planned one.</summary>
    public double Progress { get => (double)GetValue(ProgressProperty); set => SetValue(ProgressProperty, value); }

    const double Stagger = .7;
    static readonly Geometry Tile = Squircle();
    static readonly Brush Hot = Frozen(new LinearGradientBrush(Color.FromRgb(0xFF, 0x9F, 0x5E), Color.FromRgb(0xFF, 0x5A, 0x12), 90)), Light = Frozen(new SolidColorBrush(Color.FromArgb(0xE6, 255, 255, 255))), Smoke = Frozen(new SolidColorBrush(Color.FromArgb(0xE6, 0xB9, 0xBE, 0xC8)));
    static readonly Brush Shade = Frozen(new SolidColorBrush(Color.FromArgb(0x40, 6, 12, 30))), Bar = Frozen(new SolidColorBrush(Color.FromArgb(0x59, 255, 255, 255))), DarkBar = Frozen(new SolidColorBrush(Color.FromArgb(0x8C, 20, 21, 25))), Ink = Frozen(new SolidColorBrush(Color.FromRgb(0x1B, 0x24, 0x40)));

    Desk? _desk; Stage? _stage; IReadOnlyDictionary<string, Spot> _from = new Dictionary<string, Spot>(), _to = new Dictionary<string, Spot>(); readonly Dictionary<string, ImageSource?> _images = [];
    IconLook _theme; int _hover = -1, _focus = -1;

    public bool Live { get; init; }
    /// <summary>Shows the real icons, but something on top of it handles the mouse and keyboard.</summary>
    public bool Passive { get; init; }
    public event Action<DesktopIcon>? PinToggled;
    /// <summary>The chosen group, or null for "let Deskchin decide".</summary>
    public event Action<DesktopIcon, string?>? Regrouped;

    public DesktopMap() { FlowDirection = FlowDirection.LeftToRight; SnapsToDevicePixels = true; RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.HighQuality); ToolTipService.SetInitialShowDelay(this, 250); }

    /// <param name="look">Draw the icons restyled in this look, or null for their own.</param>
    public void Show(Desk desk, Stage stage, IReadOnlyDictionary<string, Spot> to, IconLook theme, IconLook? look, bool play)
    {
        _desk = desk; _stage = stage; _from = Desk.Places(stage.Icons); _to = to; _theme = theme; _images.Clear();
        if (Live) { Focusable = !Passive; AutomationProperties.SetName(this, Text.MapName); foreach (var i in stage.Icons) _images[i.Id] = (look is { } l ? desk.Image(i, to[i.Id], l, 96, stage) : desk.Image(i.Id)).Shown(); }
        if (play) Play(); else { BeginAnimation(ProgressProperty, null); Progress = 1; }
        InvalidateMeasure(); InvalidateVisual();
    }

    public void Play()
    {
        if (!SystemParameters.ClientAreaAnimation) { Progress = 1; InvalidateVisual(); return; }
        BeginAnimation(ProgressProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(Live ? 1200 : 950)));
    }

    double Ratio => _stage is { } s ? (double)s.Bounds.Height / s.Bounds.Width : .5625;
    protected override System.Windows.Size MeasureOverride(System.Windows.Size room)
    {
        var w = double.IsInfinity(room.Width) ? room.Height / Ratio : room.Width; if (w * Ratio > room.Height) w = room.Height / Ratio; return new(w, w * Ratio);
    }
    protected override System.Windows.Size ArrangeOverride(System.Windows.Size s) { var w = Math.Min(s.Width, s.Height / Ratio); return new(w, w * Ratio); }

    double Scale => _stage is { } s ? ActualWidth / s.Bounds.Width : 1;
    /// <summary>A monitor's place on the map. With several there is a thin gap between them.</summary>
    Rect OnMap(Area a) { var b = _stage!.Bounds; var r = new Rect((a.Left - b.Left) * Scale, (a.Top - b.Top) * Scale, a.Width * Scale, a.Height * Scale); if (_stage.Screens.Count > 1) r.Inflate(-2, -2); return r; }
    /// <summary>A square of cells on one monitor, as the layout maker draws it.</summary>
    public Rect CellsOnMap(int screen, int column, int row, int columns, int rows) { var g = _stage!.Grids[screen]; var r = OnMap(new(g.Left + column * g.CellWidth, g.Top + row * g.CellHeight, columns * g.CellWidth, rows * g.CellHeight)); r.Intersect(OnMap(_stage.Screens[screen].Bounds)); return r; }
    /// <summary>The cell under a point on the map. Points between monitors belong to the nearest one.</summary>
    public (int Screen, int Column, int Row) CellAt(System.Windows.Point p, int? keepTo = null)
    {
        var b = _stage!.Bounds; double x = p.X / Scale + b.Left, y = p.Y / Scale + b.Top;
        double Away(Area a) => Math.Max(0, Math.Max(a.Left - x, x - a.Left - a.Width)) + Math.Max(0, Math.Max(a.Top - y, y - a.Top - a.Height));
        var n = keepTo ?? Enumerable.Range(0, _stage.Screens.Count).MinBy(i => Away(_stage.Screens[i].Bounds)); var g = _stage.Grids[n];
        return (n, Math.Clamp((int)Math.Floor((x - g.Left) / g.CellWidth), 0, g.Columns - 1), Math.Clamp((int)Math.Floor((y - g.Top) / g.CellHeight), 0, g.Rows - 1));
    }
    /// <summary>Icons are drawn a little larger than life, or nobody could recognise them at this size.</summary>
    double Side => _desk!.State.IconSize * Scale * (Live ? 1.3 : 1.12);

    System.Windows.Point Centre(string id, int order, int count, out bool flying)
    {
        Spot a = _from.TryGetValue(id, out var f) ? f : _to[id], b = _to[id]; var start = Stagger * order / Math.Max(1, count); var t = Math.Clamp(Progress * (1 + Stagger) - start, 0, 1);
        flying = t > 0 && t < 1 && a != b; t = 1 - Math.Pow(1 - t, 3); var half = _desk!.State.IconSize / 2.0; System.Windows.Point p = Place(a), q = Place(b); return new(p.X + (q.X - p.X) * t, p.Y + (q.Y - p.Y) * t);

        System.Windows.Point Place(Spot s)                                                              // enlarged icons must not be cut off at their monitor's rim
        {
            var all = _stage!.Bounds; var r = OnMap(_stage.Screens[_stage.ScreenOf(s)].Bounds); var edge = Side / 2 + Math.Min(3, Side * .2); double x = (s.X + half - all.Left) * Scale, y = (s.Y + half - all.Top) * Scale;
            return new(Math.Clamp(x, r.Left + edge, Math.Max(r.Left + edge, r.Right - edge)), Math.Clamp(y, r.Top + edge, Math.Max(r.Top + edge, r.Bottom - edge)));
        }
    }

    protected override void OnRender(DrawingContext dc)
    {
        if (_desk is not { } desk || _stage is not { } stage || ActualWidth < 1) return;
        var radius = (Live ? 18.0 : 14.0) / (stage.Screens.Count > 1 ? 1.5 : 1); var icons = stage.Icons; var side = Side; var rim = new Pen(new SolidColorBrush(Color.FromArgb(0x66, 255, 255, 255)), 1);
        for (var n = 0; n < stage.Screens.Count; n++)
        {
            var r = OnMap(stage.Screens[n].Bounds); var work = OnMap(new(stage.Grids[n].Left, stage.Grids[n].Top, stage.Grids[n].Width, stage.Grids[n].Height)); if (stage.Screens.Count > 1) work.Inflate(2, 2);
            dc.PushClip(new RectangleGeometry(r, radius, radius)); dc.DrawImage(desk.Walls[stage.Source[n]].Shown(), r);
            work.Intersect(r); dc.DrawGeometry(_theme == IconLook.Glass ? Bar : DarkBar, null, new CombinedGeometry(GeometryCombineMode.Exclude, new RectangleGeometry(r), new RectangleGeometry(work)));      // whatever is outside the work area is the taskbar
            dc.Pop(); r.Inflate(-.5, -.5); dc.DrawRoundedRectangle(null, rim, r, radius, radius);
        }

        for (var pass = 0; pass < 2; pass++)                                                                  // moving icons fly over the ones at rest
            for (var i = 0; i < icons.Count; i++)
            {
                var c = Centre(icons[i].Id, i, icons.Count, out var flying); if (flying != (pass == 1)) continue;
                if (Live && _images.GetValueOrDefault(icons[i].Id) is { } image) dc.DrawImage(image, new(c.X - side / 2, c.Y - side / 2, side, side));
                else { Put(dc, c.X, c.Y + side * .06, side, Shade, null); Put(dc, c.X, c.Y, side, flying ? Hot : _theme == IconLook.Glass ? Light : Smoke, null); }
                if (Live && icons[i].Pinned) { var p = new System.Windows.Point(c.X + side * .42, c.Y - side * .42); dc.DrawEllipse(Brushes.White, null, p, side * .2, side * .2); dc.DrawEllipse(Ink, null, p, side * .1, side * .1); }
                if (Live && (i == _hover || i == _focus && IsKeyboardFocused)) Put(dc, c.X, c.Y, side * 1.22, null, new Pen(Brushes.White, 2));
            }
    }

    static void Put(DrawingContext dc, double x, double y, double side, Brush? fill, Pen? pen)
    {
        if (pen is not null) pen.Thickness /= side / 2;
        dc.PushTransform(new MatrixTransform(side / 2, 0, 0, side / 2, x, y)); dc.DrawGeometry(fill, pen, Tile); dc.Pop();
    }

    static Geometry Squircle()
    {
        var g = new StreamGeometry(); using (var c = g.Open())
            for (var i = 0; i <= 48; i++)
            {
                var a = i * Math.PI / 24; double x = Math.Cos(a), y = Math.Sin(a); var p = new System.Windows.Point(Math.Sign(x) * Math.Pow(Math.Abs(x), .4), Math.Sign(y) * Math.Pow(Math.Abs(y), .4));
                if (i == 0) c.BeginFigure(p, true, true); else c.LineTo(p, true, true);
            }
        g.Freeze(); return g;
    }
    static Brush Frozen(Brush b) { b.Freeze(); return b; }

    // ---- choosing an icon, by mouse or keyboard ----
    int At(System.Windows.Point p)
    {
        if (!Live || Passive || _stage is null) return -1; var icons = _stage.Icons; var reach = Side * .65;
        for (var i = icons.Count - 1; i >= 0; i--) { var c = Centre(icons[i].Id, i, icons.Count, out _); if (Math.Abs(c.X - p.X) <= reach && Math.Abs(c.Y - p.Y) <= reach) return i; }
        return -1;
    }

    void Hover(int i)
    {
        if (i == _hover) return; _hover = i; Cursor = i >= 0 ? Cursors.Hand : null; ToolTip = i >= 0 ? Describe(_stage!.Icons[i]) : null; InvalidateVisual();
    }
    string Describe(DesktopIcon i) => $"{i.Name}\n{_desk!.NameOf(i.Group)}" + (i.Pinned ? (Text.Fa ? "، " : ", ") + Text.Pinned : "");

    protected override void OnMouseMove(MouseEventArgs e) => Hover(At(e.GetPosition(this)));
    protected override void OnMouseLeave(MouseEventArgs e) => Hover(-1);
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) { if (At(e.GetPosition(this)) is >= 0 and var i) { _focus = i; Focus(); PinToggled?.Invoke(_stage!.Icons[i]); e.Handled = true; } }
    protected override void OnMouseRightButtonUp(MouseButtonEventArgs e) { if (At(e.GetPosition(this)) is >= 0 and var i) { OpenMenu(_stage!.Icons[i], true); e.Handled = true; } }
    protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e) { if (_focus < 0 && Live) _focus = 0; InvalidateVisual(); }
    protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e) => InvalidateVisual();

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (!Live || Passive || _stage is not { Icons: { Count: > 0 } icons }) return; _focus = Math.Clamp(_focus, 0, icons.Count - 1);
        if (e.Key is Key.Left or Key.Right or Key.Up or Key.Down) { _focus = Next(icons, e.Key); Announce(icons[_focus]); InvalidateVisual(); }
        else if (e.Key is Key.Space or Key.Enter) PinToggled?.Invoke(icons[_focus]);
        else if (e.Key == Key.Apps || e.Key == Key.F10 && Keyboard.Modifiers == ModifierKeys.Shift || e.Key == Key.System && e.SystemKey == Key.F10) OpenMenu(icons[_focus], false);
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
    void Announce(DesktopIcon i) { AutomationProperties.SetHelpText(this, Describe(i)); UIElementAutomationPeer.FromElement(this)?.RaiseNotificationEvent(AutomationNotificationKind.Other, AutomationNotificationProcessing.MostRecent, Describe(i), "icon"); }
    protected override AutomationPeer OnCreateAutomationPeer() => new FrameworkElementAutomationPeer(this);

    void OpenMenu(DesktopIcon icon, bool atMouse)
    {
        var menu = new ContextMenu { PlacementTarget = this, FlowDirection = Text.Fa ? FlowDirection.RightToLeft : FlowDirection.LeftToRight, Placement = atMouse ? System.Windows.Controls.Primitives.PlacementMode.MousePoint : System.Windows.Controls.Primitives.PlacementMode.Center };
        var pin = new MenuItem { Header = icon.Pinned ? Text.Unpin : Text.PinIt }; pin.Click += (_, _) => PinToggled?.Invoke(icon); menu.Items.Add(pin); menu.Items.Add(new Separator());
        GroupMenu.Fill(menu, _desk!, icon, g => Regrouped?.Invoke(icon, g));
        menu.IsOpen = true;
    }
}
