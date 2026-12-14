using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Deskchin.Render;
using Deskchin.Shared;
namespace Deskchin.App;

/// <summary>Colours, fonts and logo for each theme and language. Values come from brand/README.md.</summary>
static class Look
{
    static Uri Pack(string path) => new("pack://application:,,,/Deskchin;component/" + path);
    static FontFamily Font(string first) => new(Pack(""), string.Join(", ", new[] { first, "Inter", "Anjoman Max", "Vazirmatn" }.Distinct().Select(f => "./Fonts/#" + f)));

    public static void Apply(IconLook theme, bool persian)
    {
        var r = Application.Current.Resources; var glass = theme == IconLook.Glass;
        void B(string key, string light, string dark) { var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(glass ? light : dark)); b.Freeze(); r[key] = b; }
        B("Veil", "#DEF5F8FE", "#DE15161A"); B("Solid", "#FFFFFFFF", "#FF2B2D34"); B("Ink", "#1B2440", "#F2F3F5"); B("Quiet", "#4A5675", "#A3A8B3");
        B("Fill", "#8CFFFFFF", "#1FFFFFFF"); B("FillHover", "#E6FFFFFF", "#38FFFFFF"); B("Rim", "#1F1B2440", "#2EFFFFFF"); B("Track", "#291B2440", "#38FFFFFF"); B("On", "#1D3F9E", "#8A91A0");
        B("Hot", "#FF6A1F", "#FF7A33"); B("HotHover", "#FF8342", "#FF9155"); B("HotInk", "#1B2440", "#15161A");
        r["FontBody"] = Font(persian ? "Anjoman Max" : "Inter"); r["FontHead"] = persian ? Font("Anjoman Max") : new FontFamily(Pack(""), "./Fonts/#Space Grotesk, ./Fonts/#Inter, ./Fonts/#Vazirmatn");
        r["WeightHead"] = persian ? FontWeights.ExtraBold : FontWeights.Normal;      // Space Grotesk is shipped as its SemiBold cut only
    }

    static string Name(IconLook t) => t == IconLook.Glass ? "glass" : "graphite";
    public static ImageSource Mark(IconLook t) => new BitmapImage(Pack($"Brand/deskchin-{Name(t)}-512.png"));
    public static ImageSource WindowIcon(IconLook t) => BitmapFrame.Create(Pack($"Brand/deskchin-{Name(t)}.ico"), BitmapCreateOptions.None, BitmapCacheOption.OnLoad);

    /// <summary>The name as drawn by the brand: one orange dot, on the i or on the nun.</summary>
    public static Drawing Wordmark(bool persian, IconLook theme)
    {
        using var reader = new StreamReader(Application.GetResourceStream(Pack($"Brand/wordmark-{(persian ? "fa" : "en")}.paths")).Stream);
        var paths = reader.ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries).Skip(1).Select(l => l.Split('|', 2)[1].Trim()).ToList(); var dot = persian ? paths.Count - 1 : 9;
        var r = Application.Current.Resources; var rest = new GeometryGroup { FillRule = FillRule.Nonzero }; var body = paths.Where((_, i) => i != dot).Select(p => p.StartsWith('F') ? p[2..] : p);
        var all = new DrawingGroup(); all.Children.Add(new GeometryDrawing((Brush)r["Ink"], null, Geometry.Parse("F1" + string.Concat(body)))); all.Children.Add(new GeometryDrawing((Brush)r["Hot"], null, Geometry.Parse(paths[dot])));
        all.Freeze(); return all;
    }
}
