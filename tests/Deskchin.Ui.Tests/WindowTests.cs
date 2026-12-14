using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Deskchin.Core;
using Deskchin.Render;
using Deskchin.Shared;
namespace Deskchin.Ui.Tests;

public static class Headless
{
    /// <summary>Everything the tests write goes to a folder of their own.</summary>
    [ModuleInitializer] internal static void OwnFolder() => Environment.SetEnvironmentVariable("DESKCHIN_DATA", Directory.CreateTempSubdirectory("deskchin-ui-").FullName);
    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>().UseSkia().UseHeadless(new() { UseHeadlessDrawing = false });
    public static HeadlessUnitTestSession Session { get; } = HeadlessUnitTestSession.StartNew(typeof(Headless));
}

/// <summary>The real window over a desktop in memory, used with mouse and keyboard.</summary>
public class WindowTests
{
    static readonly string? Pictures = Environment.GetEnvironmentVariable("DESKCHIN_PICTURES");

    static Task Use(FakeDesktop desktop, Func<MainWindow, Task> test, bool fa = false, IconLook theme = IconLook.Glass, Os os = Os.Mac) => Headless.Session.Dispatch(async () =>
    {
        foreach (var f in new[] { "history", "layouts.json", "settings.json" }) { var p = Path.Combine(Settings.Folder, f); if (Directory.Exists(p)) Directory.Delete(p, true); else if (File.Exists(p)) File.Delete(p); }
        Text.On = os; App.Desktop = desktop; var w = new MainWindow(new Settings { Language = fa ? "fa" : "en", Theme = theme }, desktop); w.Show(); try { await Until(() => !w.Part<StackPanel>("TroubleScreen").IsVisible || desktop.Broken is not null && w.Part<Button>("RetryButton").IsVisible); await test(w); } finally { w.Close(); Text.Fa = false; Text.On = Os.Windows; }
        return true;
    }, CancellationToken.None);

    static async Task Until(Func<bool> done) { for (var i = 0; i < 400 && !done(); i++) { await Task.Delay(25); Dispatcher.UIThread.RunJobs(); } Assert.True(done(), "waited ten seconds for nothing"); }
    static async Task Settle(int ms = 60) { for (var i = 0; i < ms / 15 + 1; i++) { AvaloniaHeadlessPlatform.ForceRenderTimerTick(); Dispatcher.UIThread.RunJobs(); await Task.Delay(15); } }
    static void Picture(MainWindow w, string name) { if (Pictures is null) return; Directory.CreateDirectory(Pictures); w.CaptureRenderedFrame()!.Save(Path.Combine(Pictures, name + ".png"), new Avalonia.Media.Imaging.PngBitmapEncoderOptions()); }
    static Point Middle(Control c, MainWindow w) => c.TranslatePoint(new(c.Bounds.Width / 2, c.Bounds.Height / 2), w)!.Value;
    static async Task Click(MainWindow w, Control c) { c.BringIntoView(); await Settle(); var p = Middle(c, w); w.MouseMove(p); w.MouseDown(p, MouseButton.Left); w.MouseUp(p, MouseButton.Left); await Settle(); }
    static Button Layout(MainWindow w, string name) => w.Part<UniformGrid>("LayoutGrid").GetVisualDescendants().OfType<Button>().First(b => AutomationProperties.GetName(b)!.StartsWith(name + "."));
    static string Notice(MainWindow w) => w.Part<Border>("Notice").IsVisible ? w.Part<TextBlock>("NoticeText").Text! : "";

    [Theory] [InlineData(false, IconLook.Glass)] [InlineData(true, IconLook.Glass)] [InlineData(false, IconLook.Graphite)] [InlineData(true, IconLook.Graphite)]
    public Task Arranges_and_puts_back(bool fa, IconLook theme)
    {
        var desktop = new FakeDesktop(); var before = Desk.Places(desktop.Items); var tag = $"{(fa ? "fa" : "en")}-{theme}".ToLowerInvariant();
        return Use(desktop, async w =>
        {
            await Settle(200); Picture(w, "picker-" + tag); Assert.True(w.Part<UniformGrid>("LayoutGrid").Children.Count >= 10);
            await Click(w, Layout(w, Text.Layout(LayoutKind.ThreeSides, 1).Name)); await Settle(1500); Picture(w, "preview-" + tag); Assert.True(w.Part<Avalonia.Controls.Grid>("Preview").IsVisible); Assert.Equal(0, desktop.Moves);
            await Click(w, w.Part<CheckBox>("LookSwitch")); await Settle(100); Picture(w, "look-" + tag);
            await Click(w, w.Part<Button>("ArrangeButton")); await Until(() => desktop.Any && w.Part<Button>("ArrangeButton").IsEnabled); await Settle(); Picture(w, "done-" + tag);
            Assert.NotEqual(before, Desk.Places(desktop.Items)); Assert.Contains(Text.Done(22, 0), Notice(w));
            await Click(w, w.Part<Button>("PutBackButton")); await Until(() => !desktop.Any && Notice(w) == Text.Restored); Assert.Equal(before, Desk.Places(desktop.Items));
        }, fa, theme);
    }

    [Fact] public Task Says_what_is_wrong_and_tries_again()
    {
        var desktop = new FakeDesktop { Broken = Trouble.NoPermission };
        return Use(desktop, async w =>
        {
            await Settle(); Picture(w, "trouble"); Assert.Equal(Text.NoDesktop(Trouble.NoPermission), w.Part<TextBlock>("TroubleText").Text);
            desktop.Broken = null; await Click(w, w.Part<Button>("RetryButton")); await Until(() => w.Part<Avalonia.Controls.Grid>("Picker").IsVisible);
        });
    }

    [Theory] [InlineData(false)] [InlineData(true)]
    public Task Builds_a_layout_by_drawing(bool fa) => Use(new FakeDesktop(2), async w =>
    {
        await Settle(); Picture(w, "two-monitors-" + (fa ? "fa" : "en")); await Click(w, w.Part<Button>("MakeOwn")); var canvas = w.Part<AreaCanvas>("Canvas"); await Settle();
        var from = canvas.TranslatePoint(new(canvas.Bounds.Width * .05, canvas.Bounds.Height * .1), w)!.Value; var to = canvas.TranslatePoint(new(canvas.Bounds.Width * .2, canvas.Bounds.Height * .8), w)!.Value;
        w.MouseMove(from); w.MouseDown(from, MouseButton.Left); w.MouseMove(to); w.MouseUp(to, MouseButton.Left); await Settle(); Assert.Single(canvas.Areas); Assert.Equal(0, canvas.Areas[0].Screen);
        await Click(w, w.Part<WrapPanel>("QuickPanel").Children.OfType<Button>().Last()); Assert.Equal(2, canvas.Areas.Count); await Settle(); Picture(w, "maker-" + (fa ? "fa" : "en"));
        await Click(w, w.Part<Button>("SaveLayout")); Assert.True(w.Part<Avalonia.Controls.Grid>("Preview").IsVisible); Assert.Equal(Text.DefaultName(1), w.Part<TextBlock>("LayoutName").Text);
        w.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null); await Settle(); Assert.NotNull(Layout(w, Text.DefaultName(1)));
    }, fa);

    [Theory] [InlineData(false)] [InlineData(true)]
    public Task Moves_an_icon_to_another_group_by_dragging(bool fa)
    {
        var desktop = new FakeDesktop();
        return Use(desktop, async w =>
        {
            await Click(w, w.Part<Button>("GroupsButton")); await Settle(); Picture(w, "groups-" + (fa ? "fa" : "en")); var board = w.Part<Avalonia.Controls.Grid>("Board");
            Border Card(string name) => board.Children.OfType<Border>().First(c => AutomationProperties.GetName(c) == name);
            var item = Card(Text.Of(Category.Pictures)).GetVisualDescendants().OfType<Button>().First(b => AutomationProperties.GetName(b)!.StartsWith("holiday.jpg")); item.BringIntoView(); await Settle(); var from = Middle(item, w); var to = Middle(Card(Text.Of(Category.Documents)), w);
            w.MouseMove(from); w.MouseDown(from, MouseButton.Left); w.MouseMove(from + new Vector(20, 4)); w.MouseMove(to); await Settle(); Picture(w, "dragging-" + (fa ? "fa" : "en")); w.MouseUp(to, MouseButton.Left); await Settle();
            Assert.Contains(Card(Text.Of(Category.Documents)).GetVisualDescendants().OfType<Button>(), b => AutomationProperties.GetName(b)!.StartsWith("holiday.jpg")); Assert.Equal(Text.AllOfType(".jpg"), w.Part<Button>("NoticeButton").Content);

            w.Part<TextBox>("NewGroupBox").Focus(); w.KeyTextInput("School"); w.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null); await Settle(); Assert.Contains(board.Children.OfType<Border>(), c => AutomationProperties.GetName(c) == "School");
        }, fa);
    }

    [Fact] public Task Pins_with_the_mouse_and_the_keyboard_and_opens_the_menu()
    {
        var desktop = new FakeDesktop();
        return Use(desktop, async w =>
        {
            await Click(w, Layout(w, Text.Layout(LayoutKind.Circle, 1).Name)); await Settle(1500); Picture(w, "circle"); var map = w.Part<DesktopMap>("Map"); map.Focus(); w.KeyPress(Key.Space, RawInputModifiers.None, PhysicalKey.Space, " "); await Settle();
            Assert.Single(w.SavedPins); w.KeyPress(Key.F10, RawInputModifiers.Shift, PhysicalKey.F10, null); await Settle(120); Picture(w, "menu");
            var item = w.GetVisualDescendants().Concat(TopLevels(w)).OfType<MenuItem>().FirstOrDefault(); Assert.NotNull(item); Assert.Equal(Text.Unpin, AutomationProperties.GetName(item));
        });
        static IEnumerable<Visual> TopLevels(MainWindow w) => w.Part<DesktopMap>("Map").LastMenu is { } m ? m.GetVisualDescendants() : [];
    }

    [Fact] public Task Notices_when_the_desktop_changed_meanwhile()
    {
        var desktop = new FakeDesktop();
        return Use(desktop, async w =>
        {
            await Settle(); desktop.Items.RemoveRange(0, 5); w.LookAgain(); await Until(() => w.Part<TextBlock>("Found").Text == Text.Found(17));
        });
    }

    [Fact] public Task Switches_language_and_theme() => Use(new FakeDesktop(), async w =>
    {
        await Click(w, w.Part<Button>("LanguageButton")); Assert.True(Text.Fa); Assert.Equal(Avalonia.Media.FlowDirection.RightToLeft, w.Part<Avalonia.Controls.Grid>("Root").FlowDirection); Assert.Equal("چه مدلی بچینم؟", w.Part<TextBlock>("Question").Text);
        await Click(w, w.Part<RadioButton>("GraphiteChoice")); Assert.Equal("#fff2f3f5", Look.Brush("Ink").ToString()); await Click(w, w.Part<StackPanel>("MonitorTabs").Children.OfType<RadioButton>().ElementAt(2)); Assert.Equal(2, w.Part<UniformGrid>("LayoutGrid").Columns);
    });
}
