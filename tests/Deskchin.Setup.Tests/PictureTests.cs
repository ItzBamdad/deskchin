using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Xunit;
namespace Deskchin.Setup.Tests;

/// <summary>Opens every page in both languages without showing a window. DESKCHIN_PICTURES=folder keeps a picture of each.</summary>
public sealed class PictureTests
{
    [Fact]
    public void Every_page_fits_in_both_languages()
    {
        Exception? bad = null; var t = new Thread(() => { try { Draw(); } catch (Exception e) { bad = e; } }); t.SetApartmentState(ApartmentState.STA); t.Start(); t.Join(); Assert.True(bad is null, bad?.ToString());
    }

    static void Draw()
    {
        if (Application.Current is null) _ = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown }; var folder = Environment.GetEnvironmentVariable("DESKCHIN_PICTURES"); var place = new Place { Folder = @"C:\Users\Someone\AppData\Local\Programs\Deskchin", Key = @"Software\DeskchinTests\none" };
        foreach (var l in new[] { "en", "fa" })
        {
            var pages = new (string Name, Action<SetupWindow> Go)[] { ("start", w => w.Start()), ("options", w => w.Options()), ("working", w => w.Working(.45)), ("done", w => w.Done()), ("denied", w => w.Fail(Trouble.Denied, () => { })), ("space", w => w.Fail(Trouble.Space, () => { })), ("damaged", w => w.Fail(Trouble.Damaged, null)), ("other-pc", w => w.Fail(Trouble.WrongWindows, null)), ("remove", w => w.AskRemove()), ("icons-kept", w => w.IconsKept()), ("removed", w => w.Removed()) };
            foreach (var (name, go) in pages)
            {
                var w = new SetupWindow(place, null, l); go(w); var all = (Grid)w.Content; w.Content = null; var host = new Border { Child = all, Resources = w.Resources, Width = 860, Height = 560 }; System.Windows.Documents.TextElement.SetFontFamily(host, w.FontFamily); System.Windows.Documents.TextElement.SetForeground(host, w.Foreground);
                host.Measure(new Size(860, 560)); host.Arrange(new Rect(0, 0, 860, 560)); host.UpdateLayout();
                var page = all.Children.OfType<Grid>().Single(); var body = (FrameworkElement)page.Children[0]; body.Measure(new Size(page.ActualWidth, double.PositiveInfinity)); Assert.True(body.DesiredSize.Height <= page.ActualHeight + .5, $"{l} {name} needs {body.DesiredSize.Height:0} of {page.ActualHeight:0}");
                if (folder is null) continue; host.UpdateLayout(); Directory.CreateDirectory(folder); var r = new RenderTargetBitmap(1290, 840, 144, 144, PixelFormats.Pbgra32); r.Render(host); var png = new PngBitmapEncoder { Frames = { BitmapFrame.Create(r) } }; using var f = File.Create(Path.Combine(folder, $"setup-{name}-{l}.png")); png.Save(f);
            }
        }
    }
}
