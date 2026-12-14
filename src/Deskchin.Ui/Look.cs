using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Deskchin.Render;
namespace Deskchin.Ui;

/// <summary>Colours, fonts and logo for each theme and language. Values come from brand/README.md.</summary>
static class Look
{
    const string Files = "avares://Deskchin/";
    static FontFamily Font(params string[] names) => new(string.Join(", ", names.Distinct().Select(n => $"{Files}Fonts#{n}")));
    public static IBrush Brush(string key) => (IBrush)Application.Current!.Resources[key]!;

    public static void Apply(IconLook theme, bool persian)
    {
        var r = Application.Current!.Resources; var glass = theme == IconLook.Glass; Application.Current.RequestedThemeVariant = glass ? Avalonia.Styling.ThemeVariant.Light : Avalonia.Styling.ThemeVariant.Dark;
        void B(string key, string light, string dark) => r[key] = new Avalonia.Media.Immutable.ImmutableSolidColorBrush(Color.Parse(glass ? light : dark));
        B("Veil", "#DEF5F8FE", "#DE15161A"); B("Solid", "#FFFFFFFF", "#FF2B2D34"); B("Ink", "#1B2440", "#F2F3F5"); B("Quiet", "#4A5675", "#A3A8B3");
        B("Fill", "#8CFFFFFF", "#1FFFFFFF"); B("FillHover", "#E6FFFFFF", "#38FFFFFF"); B("Rim", "#1F1B2440", "#2EFFFFFF"); B("Track", "#291B2440", "#38FFFFFF"); B("On", "#1D3F9E", "#8A91A0");
        B("Hot", "#FF6A1F", "#FF7A33"); B("HotHover", "#FF8342", "#FF9155"); B("HotInk", "#1B2440", "#15161A");
        r["FontBody"] = Font(persian ? "Anjoman Max" : "Inter", "Inter", "Anjoman Max", "Vazirmatn"); r["FontHead"] = persian ? r["FontBody"] : Font("Space Grotesk", "Inter", "Anjoman Max", "Vazirmatn");
        r["WeightHead"] = persian ? FontWeight.ExtraBold : FontWeight.SemiBold;
    }

    static string Name(IconLook t) => t == IconLook.Glass ? "glass" : "graphite";
    public static Bitmap Mark(IconLook t) => new(AssetLoader.Open(new($"{Files}Brand/deskchin-{Name(t)}-512.png")));

    /// <summary>The name as drawn by the brand: one orange dot, on the i or on the nun.</summary>
    public static IImage Wordmark(bool persian)
    {
        using var reader = new StreamReader(AssetLoader.Open(new($"{Files}Brand/wordmark-{(persian ? "fa" : "en")}.paths")));
        var paths = reader.ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries).Skip(1).Select(l => l.Split('|', 2)[1].Trim()).ToList(); var dot = persian ? paths.Count - 1 : 9;
        var body = paths.Where((_, i) => i != dot).Select(p => p.StartsWith('F') ? p[2..] : p); var all = new DrawingGroup();
        all.Children.Add(new GeometryDrawing { Brush = Brush("Ink"), Geometry = Geometry.Parse("F1 " + string.Concat(body)) }); all.Children.Add(new GeometryDrawing { Brush = Brush("Hot"), Geometry = Geometry.Parse(paths[dot]) }); return new DrawingImage(all);
    }
}
