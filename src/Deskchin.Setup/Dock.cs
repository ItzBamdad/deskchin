using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
namespace Deskchin.Setup;

/// <summary>The row of icons across the window. It is also the progress bar: the orange one carries each icon to its place.</summary>
sealed class Dock : Canvas
{
    public const int Count = 11; const double Side = 52, Step = 71.2, Lean = 14;
    readonly List<Border> _tiles = new(); readonly List<Rectangle> _empty = new(); readonly Border _hot; readonly Ellipse _glow; readonly RotateTransform _lean = new(Lean);
    public bool FromRight; public bool Still = !SystemParameters.ClientAreaAnimation;

    static Color C(string s) => (Color)ColorConverter.ConvertFromString(s);
    static LinearGradientBrush Fall(string a, string b, double angle = 70) { var l = new LinearGradientBrush(C(a), C(b), angle); l.Freeze(); return l; }

    public Dock()
    {
        Width = Step * (Count - 1) + Side; Height = Side; IsHitTestVisible = false; var light = new RadialGradientBrush();
        foreach (var (c, at) in new[] { ("#75FF7A33", 0.0), ("#2CFF6A1F", .32), ("#0FFF6A1F", .58), ("#00FF6A1F", 1.0) }) light.GradientStops.Add(new(C(c), at)); light.Freeze();
        _glow = new Ellipse { Width = 300, Height = 300, Fill = light }; Children.Add(_glow);
        for (var i = 0; i < Count; i++)
        {
            var gap = new Rectangle { Width = Side, Height = Side, RadiusX = 15, RadiusY = 15, Stroke = new SolidColorBrush(C("#40FFFFFF")), StrokeThickness = 1.3, StrokeDashArray = new() { 3, 3 }, Opacity = 0 }; SetLeft(gap, i * Step); SetTop(gap, 0); Children.Add(gap); _empty.Add(gap);
            var t = new Border { Width = Side, Height = Side, CornerRadius = new(15), Background = Fall("#3DFFFFFF", "#12FFFFFF"), BorderThickness = new(1), BorderBrush = Fall("#66FFFFFF", "#14FFFFFF", 90) }; SetLeft(t, i * Step); SetTop(t, 0); Children.Add(t); _tiles.Add(t);
        }
        _hot = new Border { Width = Side, Height = Side, CornerRadius = new(15), Background = Fall("#FFA064", "#FF5A12", 80), BorderThickness = new(1), BorderBrush = Fall("#B0FFFFFF", "#20FFFFFF", 90), RenderTransform = _lean, RenderTransformOrigin = new(.5, .5), Effect = new DropShadowEffect { BlurRadius = 18, ShadowDepth = 5, Direction = 270, Opacity = .5 } };
        Children.Add(_hot); for (var i = 0; i < Count; i++) _tiles[i].Opacity = i == Count / 2 ? 0 : 1; Carry(Count / 2, true);
    }

    void Move(IAnimatable o, DependencyProperty what, double to)
    {
        if (Still || !IsLoaded) { o.BeginAnimation(what, null); ((DependencyObject)o).SetValue(what, to); }
        else o.BeginAnimation(what, new DoubleAnimation(to, TimeSpan.FromMilliseconds(320)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
    }
    void Carry(int slot, bool hovering)
    {
        var x = slot * Step + (hovering ? 5 : 0); var y = hovering ? -18.0 : 0;
        Move(_hot, LeftProperty, x); Move(_hot, TopProperty, y); Move(_glow, LeftProperty, x + Side / 2 - 150); Move(_glow, TopProperty, y + Side / 2 - 150); Move(_lean, RotateTransform.AngleProperty, hovering ? Lean : 0);
    }

    /// <summary>0 is an empty row, 1 a full one with the orange icon settled in the last place.</summary>
    public void Fill(double share)
    {
        var n = Math.Min(Count - 1, (int)(share * Count)); int From(int i) => FromRight ? Count - 1 - i : i;
        for (var i = 0; i < Count; i++) { var there = From(i) < n; Move(_tiles[i], OpacityProperty, there ? 1 : 0); Move(_empty[i], OpacityProperty, there || share >= 1 ? 0 : 1); }
        Carry(From(n), share < 1);
    }
}
