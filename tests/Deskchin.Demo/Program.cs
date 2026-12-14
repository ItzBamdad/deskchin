using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Deskchin.App;
using Deskchin.Core;
using Deskchin.Render;
using Deskchin.Shared;
namespace Deskchin.Demo;

/// <summary>Deskchin.Demo [folder]: saves stills as PNG and the demo as numbered frames, each named after the moment it was taken. make.py turns them into small WebP files.</summary>
static class Program
{
    const int W = 1240, H = 800; static string _out = ""; static Point _mouse = new(700, 560);

    [STAThread] static void Main(string[] args)
    {
        _out = Path.GetFullPath(args.Length > 0 ? args[0] : "demo"); Directory.CreateDirectory(_out); var data = Path.Combine(Path.GetTempPath(), "deskchin-demo-" + Guid.NewGuid().ToString("N")); Environment.SetEnvironmentVariable("DESKCHIN_DATA", data);
        var app = new App.App { StylesOnly = true }; app.InitializeComponent(); app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
        app.Dispatcher.InvokeAsync(async () => { try { foreach (var fa in new[] { false, true }) { await Stills(fa); await Film(fa); } } catch (Exception e) { Console.Error.WriteLine(e); Environment.ExitCode = 1; } finally { if (Directory.Exists(data)) Directory.Delete(data, true); Process.GetCurrentProcess().Kill(); } });
        System.Windows.Threading.Dispatcher.Run();
    }

    static async Task<MainWindow> Open(bool fa, IconLook look)
    {
        if (Directory.Exists(Settings.Folder)) Directory.Delete(Settings.Folder, true);
        var w = new MainWindow(new Settings { Language = fa ? "fa" : "en", Theme = look }, new SampleDesktop()) { WindowStartupLocation = WindowStartupLocation.Manual, Left = -4000, Top = 0, ShowInTaskbar = false, ShowActivated = false, Width = W, Height = H }; w.Show(); await Task.Delay(900); return w;
    }

    static async Task Stills(bool fa)
    {
        var tail = fa ? "-fa" : "-en"; var w = await Open(fa, IconLook.Glass); Save("layouts" + tail, w);
        Press(Card(w, LayoutKind.ThreeSides)); w.Part<CheckBox>("LookSwitch").IsChecked = true; await Task.Delay(2200); Save("preview-glass" + tail, w); w.Close();

        w = await Open(fa, IconLook.Graphite); Press(Card(w, LayoutKind.Frame)); w.Part<CheckBox>("LookSwitch").IsChecked = true; await Task.Delay(2200); Save("preview-graphite" + tail, w);
        Press(w.Part<Button>("BackButton")); await Task.Delay(300); Press(w.Part<Button>("GroupsButton")); await Task.Delay(600); Save("groups" + tail, w); w.Close();

        w = await Open(fa, IconLook.Graphite);
        new PresetStore(Settings.Folder).Save(new("sample", fa ? "میز کار" : "My desk", 1, [new(0, 0, 0, .24, 1) { Groups = ["Browser", "Chat", "Office", "Tools"] }, new(0, .34, 0, .78, .25) { Groups = ["Creative", "Media", "Games"] }, new(0, .84, .12, 1, 1) { Groups = ["Documents", "Pictures", "Folders"] }])); w.Close();
        var again = new MainWindow(new Settings { Language = fa ? "fa" : "en", Theme = IconLook.Graphite }, new SampleDesktop()) { WindowStartupLocation = WindowStartupLocation.Manual, Left = -4000, Top = 0, ShowInTaskbar = false, ShowActivated = false, Width = W, Height = H }; again.Show(); await Task.Delay(900);
        Press(Cards(again).Select(c => c.Parent).OfType<System.Windows.Controls.Grid>().SelectMany(g => g.Children.OfType<Button>()).First(b => b.Content is string)); await Task.Delay(600); Save("own-layout" + tail, again); again.Close();
    }

    static async Task Film(bool fa)
    {
        var folder = Path.Combine(_out, fa ? "film-fa" : "film-en"); if (Directory.Exists(folder)) Directory.Delete(folder, true); Directory.CreateDirectory(folder);
        var w = await Open(fa, IconLook.Glass); var clock = Stopwatch.StartNew(); var done = false; _mouse = fa ? new(560, 640) : new(700, 640);
        byte[]? last = null; var saving = new List<Task>();
        async Task Roll() { while (!done) { var at = clock.ElapsedMilliseconds; var b = Shot(w, _mouse); var px = new byte[W * H * 4]; b.CopyPixels(px, W * 4, 0); if (last is null || !px.AsSpan().SequenceEqual(last)) { last = px; b.Freeze(); saving.Add(Task.Run(() => Write(Path.Combine(folder, $"{at:00000}.png"), b))); } await Task.Delay(Math.Max(1, 50 - (int)(clock.ElapsedMilliseconds - at))); } }
        var rolling = Roll();
        var card = Card(w, LayoutKind.ThreeSides); await Task.Delay(900); await Glide(w, card); await Task.Delay(350); Press(card); await Task.Delay(2300);
        var look = w.Part<CheckBox>("LookSwitch"); await Glide(w, look); look.IsChecked = true; await Task.Delay(1300);
        var dark = w.Part<RadioButton>("GraphiteChoice"); await Glide(w, dark); dark.IsChecked = true; await Task.Delay(1300);
        var go = w.Part<Button>("ArrangeButton"); await Glide(w, go); await Task.Delay(250); Press(go); await Task.Delay(2200); done = true; await rolling; await Task.WhenAll(saving); File.WriteAllText(Path.Combine(folder, "end.txt"), clock.ElapsedMilliseconds.ToString()); w.Close();
    }

    static async Task Glide(MainWindow w, FrameworkElement to)
    {
        var a = _mouse; var b = to.TransformToAncestor(Content(w)).Transform(new(to.ActualWidth / 2, to.ActualHeight * (to.ActualHeight > 120 ? .4 : .6))); var t = Stopwatch.StartNew(); const double all = 750;
        while (t.ElapsedMilliseconds < all) { var k = t.ElapsedMilliseconds / all; k = k * k * (3 - 2 * k); _mouse = new(a.X + (b.X - a.X) * k, a.Y + (b.Y - a.Y) * k); await Task.Delay(12); } _mouse = b;
    }

    static FrameworkElement Content(Window w) => (FrameworkElement)w.Content;
    static T Part<T>(this Window w, string name) where T : FrameworkElement => (T)w.FindName(name);
    static IEnumerable<Button> Cards(Window w) => w.Part<UniformGrid>("LayoutGrid").Children.OfType<System.Windows.Controls.Grid>().Select(g => (Button)g.Children[0]);
    static Button Card(Window w, LayoutKind kind) { var (name, note) = Text.Layout(kind, 1); return Cards(w).First(b => AutomationProperties.GetName(b) == $"{name}. {note}"); }
    static void Press(ButtonBase b) => b.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));

    static void Save(string name, Window w) => Write(Path.Combine(_out, name + ".png"), Shot(w, null, 1.5));
    static void Write(string path, BitmapSource b) { var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(b)); using var f = File.Create(path); e.Save(f); }
    static RenderTargetBitmap Shot(Window w, Point? mouse, double scale = 1)
    {
        w.UpdateLayout(); var r = new RenderTargetBitmap((int)(W * scale), (int)(H * scale), 96 * scale, 96 * scale, PixelFormats.Pbgra32); var v = new DrawingVisual(); var body = Content(w);
        using (var d = v.RenderOpen()) d.DrawRectangle(w.Background, null, new(0, 0, W, H)); r.Render(v); r.Render(body);
        if (mouse is { } m)
        {
            var p = new DrawingVisual(); using (var d = p.RenderOpen()) { d.PushTransform(new TranslateTransform(m.X, m.Y)); d.PushTransform(new ScaleTransform(1.35, 1.35)); d.DrawGeometry(Brushes.White, new Pen(Brushes.Black, 1.2) { LineJoin = PenLineJoin.Round }, Geometry.Parse("M0,0 L0,17 L4,13.3 L6.6,19.2 L9.3,18 L6.8,12.2 L12.2,12.2 Z")); }
            r.Render(p);
        }
        return r;
    }
}
