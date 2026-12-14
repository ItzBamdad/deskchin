using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using static Deskchin.Setup.Say;
namespace Deskchin.Setup;

/// <summary>One black window: the names on top, the dock in the middle, and what there is to decide below it.</summary>
sealed class SetupWindow : Window
{
    readonly Place _place; readonly Package? _package; readonly Dock _dock = new(); readonly Grid _page = new(); readonly Button _close; readonly ResourceDictionary _styles;
    string _language; bool _busy, _desktopIcon = true, _settingsToo; readonly bool _remove, _update; readonly string _had = "";

    static SolidColorBrush B(string s) { var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(s)); b.Freeze(); return b; }
    static readonly Brush Ink = B("#F2F3F5"), Quiet = B("#A3A8B3");
    static Uri Pack(string path) => new("pack://application:,,,/DeskchinSetup;component/" + path);
    static FontFamily Font(params string[] names) => new(Pack(""), string.Join(", ", names.Select(n => "./Fonts/#" + n)));
    static readonly FontFamily English = Font("Inter", "Vazirmatn"), EnglishHead = Font("Space Grotesk", "Inter"), Persian = Font("Anjoman Max", "Vazirmatn", "Inter");

    public SetupWindow(Place place, Package? package, string? language)
    {
        _place = place; _package = package; _remove = package is null; _language = language ?? "en"; var here = place.Installed(); _update = here is not null; _had = here?.Version ?? "";
        Title = _remove ? "Deskchin" : "Deskchin Setup | نصب دسک‌چین"; Width = 860; Height = 560; WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.CanMinimize; WindowStartupLocation = WindowStartupLocation.CenterScreen;
        UseLayoutRounding = true; Background = B("#08090B"); Foreground = Ink; FontFamily = English; Icon = BitmapFrame.Create(Pack("Brand/deskchin-graphite.ico"), BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        _styles = new ResourceDictionary { Source = new("/DeskchinSetup;component/Styles.xaml", UriKind.Relative) }; Resources.MergedDictionaries.Add(_styles);

        var back = new RadialGradientBrush { Center = new(.5, -.1), GradientOrigin = new(.5, -.1), RadiusX = 1, RadiusY = 1 };
        foreach (var (c, at) in new[] { ("#24262C", 0.0), ("#131418", .45), ("#08090B", 1.0) }) back.GradientStops.Add(new((Color)ColorConverter.ConvertFromString(c), at));
        var all = new Grid { Background = back };
        all.Children.Add(Wordmark(false, 34, HorizontalAlignment.Left, 63)); all.Children.Add(Wordmark(true, 52, HorizontalAlignment.Right, 54));
        _dock.HorizontalAlignment = HorizontalAlignment.Center; _dock.VerticalAlignment = VerticalAlignment.Top; _dock.Margin = new(0, 206, 0, 0); all.Children.Add(_dock);
        _page.Margin = new(48, 306, 48, 36); all.Children.Add(_page);
        _close = Chrome("M0,0 L10,10 M10,0 L0,10", "Close | بستن", Close); var small = Chrome("M0,5 L10,5", "Minimise | کوچیک کردن", () => WindowState = WindowState.Minimized);
        all.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Children = { small, _close } });
        all.Children.Add(new Border { BorderBrush = B("#24FFFFFF"), BorderThickness = new(1), IsHitTestVisible = false }); Content = all;

        MouseLeftButtonDown += (_, e) => { if (e.ButtonState == MouseButtonState.Pressed) DragMove(); };
        SourceInitialized += (_, _) => { var round = 2; _ = DwmSetWindowAttribute(new WindowInteropHelper(this).Handle, 33, ref round, 4); };
        Closing += (_, e) => e.Cancel = _busy; KeyDown += (_, e) => { if (e.Key == Key.Escape && !_busy) Close(); };
        if (_remove) AskRemove(); else Start();
    }

    // ---- pieces ----
    static FrameworkElement Wordmark(bool fa, double height, HorizontalAlignment side, double top)
    {
        using var r = new StreamReader(Application.GetResourceStream(Pack($"Brand/wordmark-{(fa ? "fa" : "en")}.paths")).Stream);
        var paths = r.ReadToEnd().Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries).Skip(1).Select(l => l.Split(new[] { '|' }, 2)[1].Trim()).ToList(); var dot = fa ? paths.Count - 1 : 9;
        var d = new DrawingGroup(); d.Children.Add(new GeometryDrawing(Ink, null, Geometry.Parse("F1" + string.Concat(paths.Where((_, i) => i != dot).Select(p => p.StartsWith("F", StringComparison.Ordinal) ? p.Substring(2) : p)))));
        d.Children.Add(new GeometryDrawing(B("#FF7A33"), null, Geometry.Parse(paths[dot]))); d.Freeze();
        var i = new Image { Source = new DrawingImage(d), Height = height, HorizontalAlignment = side, VerticalAlignment = VerticalAlignment.Top, Margin = new(48, top, 48, 0) }; AutomationProperties.SetName(i, fa ? "دسک‌چین" : "Deskchin"); return i;
    }
    Button Chrome(string shape, string name, Action act)
    {
        var b = new Button { Style = (Style)_styles["Chrome"], Content = new System.Windows.Shapes.Path { Data = Geometry.Parse(shape), Stroke = Quiet, StrokeThickness = 1.3, Width = 11, Height = 11, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } };
        AutomationProperties.SetName(b, name); b.Click += (_, _) => act(); return b;
    }
    Button Press(string text, Action act, string style = "Main") { var b = new Button { Content = text, Style = (Style)_styles[style] }; b.Click += (_, _) => act(); return b; }
    CheckBox Tick(string text, bool on, Action<bool> set) { var c = new CheckBox { Content = text, IsChecked = on, Style = (Style)_styles["Tick"] }; c.Click += (_, _) => set(c.IsChecked == true); return c; }
    static TextBlock Line(string text, double size, Brush color, string l, bool head = false) => new()
    {
        Text = text, FontSize = l == "fa" ? size * 1.05 : size, Foreground = color, TextWrapping = TextWrapping.Wrap, FontFamily = l == "fa" ? Persian : head ? EnglishHead : English, FontWeight = head && l == "fa" ? FontWeights.ExtraBold : FontWeights.Normal
    };
    /// <summary>The two fonts have different heights. This keeps both columns in step.</summary>
    static TextBlock Even(TextBlock t, double height) { t.Height = height; t.LineHeight = height; t.LineStackingStrategy = LineStackingStrategy.BlockLineHeight; return t; }
    static StackPanel Side(string l) { var s = new StackPanel { FlowDirection = l == "fa" ? FlowDirection.RightToLeft : FlowDirection.LeftToRight }; TextElement.SetFontFamily(s, l == "fa" ? Persian : English); return s; }

    void Show(UIElement page, Button? first = null)
    {
        _page.Children.Clear(); _page.Children.Add(page); if (IsLoaded && !_dock.Still) page.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(220)));
        if (first is not null) Dispatcher.BeginInvoke(new Action(() => first.Focus()), System.Windows.Threading.DispatcherPriority.Input);
    }
    void Page(string head, string? text, IEnumerable<UIElement> more, params Button[] buttons)
    {
        var s = Side(_language); s.Children.Add(Line(head, 27, Ink, _language, true)); if (text is not null) { var t = Line(text, 15, Quiet, _language); t.Margin = new(0, 8, 0, 0); s.Children.Add(t); }
        foreach (var m in more) s.Children.Add(m);
        if (buttons.Length > 0) { var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new(0, 20, 0, 0) }; foreach (var b in buttons) { b.Margin = new(0, 0, 8, 0); row.Children.Add(b); } s.Children.Add(row); }
        Show(s, buttons.FirstOrDefault());
    }
    static readonly UIElement[] Nothing = { };
    string T(string en, string fa) => Pick(_language, en, fa);
    void Speak(string l) { _language = l; _dock.FromRight = l == "fa"; }
    static string Digits(string l, string s) => l == "fa" ? new string(s.Select(c => c is >= '0' and <= '9' ? (char)(c - '0' + '۰') : c).ToArray()) : s;

    // ---- install ----
    string Verb(string l) => !_update ? Pick(l, "Install", "نصب کن") : _had == _package?.Version ? Pick(l, "Install again", "دوباره نصب کن") : Pick(l, "Update", "به‌روزش کن");

    /// <summary>Both languages at once. The button you press decides which one Deskchin speaks from here on.</summary>
    internal void Start()
    {
        var both = new UniformGrid { Columns = 2 }; Button? main = null;
        foreach (var l in new[] { "en", "fa" })
        {
            var s = Side(l); s.Children.Add(Even(Line(Pick(l, "Every icon in its place.", "هر آیکون، سر جاش."), 19, Ink, l), 32));
            var v = Line(Pick(l, "Version ", "نسخه‌ی ") + Digits(l, _package?.Version ?? "") + Pick(l, ". Free and open source.", "، رایگان و متن‌باز"), 13.5, Quiet, l); v.Margin = new(0, 2, 0, 20); s.Children.Add(Even(v, 24));
            var go = Press(Verb(l), () => { Speak(l); Work(); }); var options = Press(Pick(l, "Options", "گزینه‌ها"), () => { Speak(l); Options(); }, "Plain"); options.Margin = new(8, 0, 0, 0);
            s.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Children = { go, options } }); both.Children.Add(s); if (l == _language) main = go;
        }
        Show(both, main);
    }

    internal void Options()
    {
        var path = new TextBlock { Text = _place.Folder, FlowDirection = FlowDirection.LeftToRight, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center, Foreground = Ink, FontSize = 14, FontFamily = English, ToolTip = _place.Folder };
        var row = new DockPanel { Margin = new(0, 14, 0, 0) };
        if (!_update)
        {
            var change = Press(T("Change", "عوضش کن"), () => { if (FolderDialog.Ask(this, _place.Folder) is { } f) { _place.Folder = string.Equals(Path.GetFileName(f), "Deskchin", StringComparison.OrdinalIgnoreCase) ? f : Path.Combine(f, "Deskchin"); Options(); } }, "Soft");
            change.Margin = new(10, 0, 0, 0); DockPanel.SetDock(change, System.Windows.Controls.Dock.Right); row.Children.Add(change);
        }
        row.Children.Add(new Border { Background = B("#14FFFFFF"), CornerRadius = new(12), Height = 42, Padding = new(14, 0, 14, 0), Child = path });
        Page(T("Where should it go?", "کجا نصب بشه؟"), null, new UIElement[] { row, Tick(T("Put an icon on the desktop", "یه آیکون هم روی دسکتاپ بذار"), _desktopIcon, on => _desktopIcon = on) }, Press(Verb(_language), Work), Press(T("Back", "برگشت"), Start, "Plain"));
    }

    internal void Working(double share) { _dock.Fill(share); Page(T("Installing…", "در حال نصب…"), T("The orange icon is carrying the files over.", "آیکون نارنجی داره فایل‌ها رو میاره."), Nothing); }
    async void Work()
    {
        Busy(true); Working(0); IProgress<double> say = new Progress<double>(p => { if (_busy) _dock.Fill(Math.Min(p, .999)); });
        try { await Sta(() => { Installer.Install(_package!, _place, _language, _desktopIcon, say.Report); return true; }); Busy(false); Done(); } catch (SetupException e) { Busy(false); Fail(e.Why, Work); }
    }

    internal void Done()
    {
        _dock.Fill(1); Page(T("Deskchin is in place.", "دسک‌چین سر جاشه."), _desktopIcon ? T("You will find it in Start and on the desktop.", "توی منوی استارت و روی دسکتاپ پیداش می‌کنی.") : T("You will find it in Start.", "توی منوی استارت پیداش می‌کنی."), Nothing,
            Press(T("Open", "بازش کن"), () => { Process.Start(new ProcessStartInfo(_place.App) { UseShellExecute = true })?.Dispose(); Close(); }), Press(T("Close", "بستن"), Close, "Plain"));
    }

    internal void Fail(Trouble why, Action? again)
    {
        var (head, text) = Failed(_language, why); var buttons = new List<Button>();
        if (again is not null && why is not (Trouble.Damaged or Trouble.WrongWindows)) buttons.Add(why == Trouble.Denied && !_update && !_remove ? Press(T("Pick another folder", "یه پوشه‌ی دیگه"), Options) : Press(T("Try again", "دوباره"), again));
        buttons.Add(Press(T("Close", "بستن"), Close, buttons.Count == 0 ? "Main" : "Plain")); Page(head, text, Nothing, buttons.ToArray());
    }

    // ---- remove ----
    internal void AskRemove()
    {
        Speak(_language); _dock.Fill(1);
        Page(T("Remove Deskchin?", "دسک‌چین حذف بشه؟"), T("Icons it redrew get their own look back. Your files stay where they are.", "آیکون‌هایی که ظاهرشون عوض شده به شکل اصلی برمی‌گردن. به فایل‌هات دست نمی‌زنه."),
            new UIElement[] { Tick(T("Also delete my settings and saved layouts", "تنظیمات و چیدمان‌های ذخیره‌شده‌م هم پاک بشه"), _settingsToo, on => _settingsToo = on) }, Press(T("Remove", "حذفش کن"), () => TakeAway(false)), Press(T("Keep it", "نگهش دار"), Close, "Plain"));
    }

    async void TakeAway(bool anyway)
    {
        Busy(true); Page(T("Removing…", "در حال حذف…"), null, Nothing);
        try
        {
            if (!anyway && !await Sta(() => Installer.PutIconsBack(_place))) { Busy(false); IconsKept(); return; }
            IProgress<double> say = new Progress<double>(p => { if (_busy) _dock.Fill(Math.Max(0, .999 - p)); });
            await Sta(() => { Installer.Remove(_place, _settingsToo && !anyway, say.Report); return true; }); Busy(false); Removed();
        }
        catch (SetupException e) { Busy(false); Fail(e.Why, () => TakeAway(anyway)); }
    }

    /// <summary>The kept pictures are in Deskchin's data folder, so removing anyway leaves that folder alone.</summary>
    internal void IconsKept() => Page(T("Some icons still have the new look", "چند تا آیکون هنوز ظاهر تازه دارن"), T("Windows needs your OK to change shared shortcuts back.", "ویندوز برای برگردوندن شورتکات‌های مشترک اجازه‌ت رو می‌خواد."), Nothing,
        Press(T("Try again", "دوباره"), () => TakeAway(false)), Press(T("Remove anyway", "همین‌طوری حذفش کن"), () => TakeAway(true), "Plain"));
    internal void Removed() { _dock.Fill(0); Page(T("Deskchin is gone.", "دسک‌چین حذف شد."), T("Thanks for trying it.", "ممنون که امتحانش کردی."), Nothing, Press(T("Close", "بستن"), Close)); }

    void Busy(bool on) { _busy = on; _close.IsEnabled = !on; }

    /// <summary>Shortcuts need a single-threaded apartment, and unpacking should not freeze the window.</summary>
    static Task<T> Sta<T>(Func<T> work)
    {
        var done = new TaskCompletionSource<T>(); var t = new System.Threading.Thread(() => { try { done.SetResult(work()); } catch (Exception e) { done.SetException(e as SetupException ?? new SetupException(Trouble.Other, e)); } });
        t.SetApartmentState(System.Threading.ApartmentState.STA); t.Start(); return done.Task;
    }
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int what, ref int value, int size);
}

/// <summary>Windows' own folder picker. .NET Framework only has the old tree.</summary>
static class FolderDialog
{
    public static string? Ask(Window owner, string from)
    {
        var d = (IFileOpenDialog)new Dialog(); d.GetOptions(out var o); d.SetOptions(o | 0x20 | 0x40);                 // folders only, real ones
        for (string? at = from; at is not null; at = Path.GetDirectoryName(at))
            if (Directory.Exists(at)) { var id = typeof(IShellItem).GUID; if (SHCreateItemFromParsingName(at, IntPtr.Zero, ref id, out var start) == 0) d.SetFolder(start); break; }
        if (d.Show(new WindowInteropHelper(owner).Handle) != 0) return null; d.GetResult(out var item); item.GetDisplayName(0x80058000, out var name); return name;
    }
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHCreateItemFromParsingName(string path, IntPtr bind, ref Guid iid, out IShellItem item);
    [ComImport, Guid("DC1C5A9C-E88A-4dde-A5A1-60F82A20AEF7")] class Dialog { }
    [ComImport, Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellItem { void _1(); void _2(); void GetDisplayName(uint kind, [MarshalAs(UnmanagedType.LPWStr)] out string name); }
    [ComImport, Guid("42f85136-db7e-439c-85f1-e4075d135fc8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IFileOpenDialog
    {
        [PreserveSig] int Show(IntPtr owner); void _1(); void _2(); void _3(); void _4(); void _5(); void SetOptions(uint o); void GetOptions(out uint o);
        void _6(); void SetFolder(IShellItem i); void _7(); void _8(); void _9(); void _10(); void _11(); void _12(); void _13(); void GetResult(out IShellItem item);
    }
}
