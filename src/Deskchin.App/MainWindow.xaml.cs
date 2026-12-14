using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using Deskchin.Core;
using Deskchin.Render;
using Deskchin.Shell;
using LayoutKind = Deskchin.Core.LayoutKind;
namespace Deskchin.App;

public partial class MainWindow : Window
{
    readonly Settings _settings; readonly Desk _desk; readonly List<(LayoutKind Kind, DesktopMap Map)> _thumbs = [];
    LayoutKind? _kind; bool _ready, _busy; Action? _noticeAct;

    public MainWindow(Settings settings)
    {
        _settings = settings; _desk = new(settings); Text.Fa = (settings.Language ?? CultureInfo.CurrentUICulture.TwoLetterISOLanguageName) == "fa";
        Look.Apply(settings.Theme, Text.Fa); InitializeComponent();
        Map.PinToggled += i => { _desk.Pin(i.Id); ShowPreview(false); }; Map.Regrouped += (i, c) => { _desk.Correct(i.Id, c); ShowPreview(true); };
        SourceInitialized += (_, _) => PaintFrame(); Loaded += (_, _) => Reload();
        StateChanged += (_, _) => Root.Margin = WindowState == WindowState.Maximized ? new(8) : new(0);                  // a maximised window hangs over the screen edge
        PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape && Preview.IsVisible && !_busy) { ShowPicker(); e.Handled = true; } };
        Paint();
    }

    IconLook Theme => _settings.Theme;

    // ---- language and theme ----
    void Paint()
    {
        Look.Apply(Theme, Text.Fa); Root.FlowDirection = Text.Fa ? FlowDirection.RightToLeft : FlowDirection.LeftToRight; Title = Text.AppName;
        Mark.Source = Look.Mark(Theme); Wordmark.Source = new DrawingImage(Look.Wordmark(Text.Fa, Theme)); Wordmark.Height = Text.Fa ? 31 : 24; Wordmark.Margin = Text.Fa ? new(12, 7, 12, 0) : new(12, 0, 12, 0); Icon = Look.WindowIcon(Theme);
        GlassChoice.Content = Text.Theme(IconLook.Glass); GraphiteChoice.Content = Text.Theme(IconLook.Graphite); GlassChoice.IsChecked = Theme == IconLook.Glass; GraphiteChoice.IsChecked = Theme == IconLook.Graphite; AutomationProperties.SetName(ThemeBox, Text.ThemeHelp);
        LanguageButton.Content = Text.Language; LanguageButton.ToolTip = Text.LanguageHelp;
        foreach (var (b, name) in new[] { (MinButton, Text.Minimise), (MaxButton, Text.Maximise), (CloseButton, Text.Close) }) { b.ToolTip = name; AutomationProperties.SetName(b, name); }
        Question.Text = Text.Question; OnlyIcons.Content = Text.OnlyIcons; PutBackHome.Content = PutBackButton.Content = Text.PutBack; BackText.Text = Text.Back; AutomationProperties.SetName(BackButton, Text.Back); MapHint.Text = Text.MapHint; RetryButton.Content = Text.Retry; TroubleText.Text = Text.NoDesktop;
        if (!_ready) return; BuildLayouts(); if (Preview.IsVisible) ShowPreview(false); CheckLook();
    }

    void PaintFrame()
    {
        var h = new WindowInteropHelper(this).Handle; if (h == IntPtr.Zero) return;
        var dark = Theme == IconLook.Graphite ? 1 : 0; _ = DwmSetWindowAttribute(h, 20, ref dark, 4);
    }
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int what, ref int value, int size);

    void OnLanguage(object s, RoutedEventArgs e) { Text.Fa = !Text.Fa; _settings.Language = Text.Fa ? "fa" : "en"; _settings.Save(); Hide(Notice); Paint(); }
    void OnTheme(object s, RoutedEventArgs e) { var chosen = s == GlassChoice ? IconLook.Glass : IconLook.Graphite; if (chosen == Theme) return; _settings.Theme = chosen; _settings.Save(); Hide(Notice); Paint(); PaintFrame(); }

    // ---- first screen ----
    void Reload()
    {
        try { _desk.Refresh(); }
        catch (Exception e) when (e is COMException or InvalidOperationException or InvalidCastException) { _ready = false; Hide(Picker); Hide(Preview); Trouble.Visibility = Visibility.Visible; return; }
        _ready = true; Glow.Source = _desk.WallGlow; LookSwitch.IsChecked = _desk.HasLook; BuildLayouts(); ShowPicker(); CheckLook();
    }

    void BuildLayouts()
    {
        var any = _desk.State.Icons.Count > 0; Found.Text = any ? Text.Found(_desk.State.Icons.Count) : Text.Empty; OnlyIcons.IsEnabled = any; PutBackHome.Visibility = _desk.CanPutBack ? Visibility.Visible : Visibility.Collapsed;
        LayoutGrid.Children.Clear(); _thumbs.Clear(); if (!any) return;
        foreach (var kind in Enum.GetValues<LayoutKind>())
        {
            var (name, note) = Text.Layout(kind); var map = new DesktopMap(); map.Show(_desk, _desk.Plan(kind), Theme, null, false); _thumbs.Add((kind, map));
            var ring = new Border { CornerRadius = new(18), BorderThickness = new(3), BorderBrush = Brushes.Transparent, Padding = new(2), Child = map };
            var words = new StackPanel { Margin = new(6, 6, 6, 0) }; words.Children.Add(new TextBlock { Text = name, Style = (Style)FindResource("Head"), FontSize = 18 }); words.Children.Add(new TextBlock { Text = note, Style = (Style)FindResource("QuietText"), FontSize = 13.5, LineHeight = 21 });
            var all = new DockPanel { Background = Brushes.Transparent, LastChildFill = true }; DockPanel.SetDock(words, Dock.Bottom); all.Children.Add(words); all.Children.Add(ring);
            var button = new Button { Style = (Style)FindResource("Layout"), Content = all, Margin = new(5, 0, 5, 12), VerticalAlignment = VerticalAlignment.Top }; AutomationProperties.SetName(button, $"{name}. {note}");
            void Mark(bool on) => ring.BorderBrush = on ? (Brush)FindResource("Ink") : Brushes.Transparent;
            button.MouseEnter += (_, _) => { Mark(true); map.Play(); }; button.MouseLeave += (_, _) => Mark(button.IsKeyboardFocused); button.GotKeyboardFocus += (_, _) => { Mark(true); if (!button.IsMouseOver) map.Play(); }; button.LostKeyboardFocus += (_, _) => Mark(button.IsMouseOver);
            button.Click += (_, _) => Open(kind); LayoutGrid.Children.Add(button);
        }
    }

    void ShowPicker() { Hide(Trouble); Hide(Preview); Picker.Visibility = Visibility.Visible; BuildLayouts(); }
    void OnBack(object s, RoutedEventArgs e) { Hide(Notice); ShowPicker(); CheckLook(); }
    void OnOnlyIcons(object s, RoutedEventArgs e) { LookSwitch.IsChecked = true; Open(null); }
    void OnRetry(object s, RoutedEventArgs e) => Reload();

    // ---- second screen ----
    void Open(LayoutKind? kind)
    {
        if (_busy) return; _kind = kind; Hide(Notice);
        try { _desk.Refresh(); } catch (Exception e) when (e is COMException or InvalidOperationException) { Reload(); return; }
        Hide(Picker); Preview.Visibility = Visibility.Visible; ShowPreview(true); ArrangeButton.Focus();
    }

    void ShowPreview(bool play)
    {
        var (name, note) = _kind is { } k ? Text.Layout(k) : Text.Keep; LayoutName.Text = name; LayoutNote.Text = note; ArrangeButton.Content = _kind is null ? Text.ApplyLook : Text.Arrange;
        LookSwitch.Content = Text.LookSwitch(Theme); var (change, leave, admin) = _desk.LookCounts(); var on = LookSwitch.IsChecked == true; LookNote.Text = on ? Text.LookNote(change, leave, admin) : ""; LookNote.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
        Map.Show(_desk, _desk.Plan(_kind), Theme, on ? Theme : null, play); PutBackButton.IsEnabled = _desk.CanPutBack && !_busy;

        GroupList.Children.Clear();
        foreach (var g in _desk.State.Icons.GroupBy(i => i.Category).OrderBy(g => g.Key))
        {
            var row = new DockPanel { Margin = new(0, 0, 0, 5) }; var count = new TextBlock { Text = Text.N(g.Count()), FontSize = 14.5, Foreground = (Brush)FindResource("Quiet") }; DockPanel.SetDock(count, Dock.Right); row.Children.Add(count);
            row.Children.Add(new TextBlock { Text = Text.Of(g.Key), FontSize = 14.5 }); row.ToolTip = string.Join("\n", g.Select(i => i.Name)); GroupList.Children.Add(row);
        }
        var state = _desk.State; WindowsNote.Text = _kind is not { } kind ? "" : state.AutoArrange ? Text.AutoArrangeNote : Layouts.IsFreeform(kind) && state.SnapToGrid ? Text.SnapNote : ""; WindowsNote.Visibility = WindowsNote.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    void OnLookSwitch(object s, RoutedEventArgs e) { if (_ready && Preview.IsVisible && !_busy) ShowPreview(false); }

    async void OnArrange(object s, RoutedEventArgs e) => await Run(Text.Working, async () =>
    {
        var look = LookSwitch.IsChecked == true ? Theme : (IconLook?)null; var had = _desk.HasLook; var r = await _desk.Arrange(_kind, look); LookSwitch.IsChecked = _desk.HasLook;
        var words = _kind is null ? "" : Text.Done(_desk.State.Icons.Count(i => !i.Pinned) - r.Stuck, r.Stuck);
        if (r.Look is { Done: > 0 } l && (look is not null || had)) words += " " + (look is null ? Text.Restored : Text.Drawn(l.Done)); if (r.Look is { Refused: > 0 and var no }) words += " " + Text.Refused(no);
        return words.Trim();
    });

    async void OnPutBack(object s, RoutedEventArgs e) => await Run(Text.Working, async () =>
    {
        var r = await _desk.PutBack(); LookSwitch.IsChecked = _desk.HasLook; return r.Look is { Refused: > 0 and var no } ? Text.Refused(no) : Text.Restored;
    });

    async void RedrawIcons() => await Run(Text.Drawing, async () => { var r = await _desk.Draw(Theme); return Text.Drawn(r.Done) + (r.Refused > 0 ? " " + Text.Refused(r.Refused) : ""); });

    /// <summary>Runs one change to the desktop. Whatever goes wrong, the window stays usable and says what happened.</summary>
    async Task Run(string doing, Func<Task<string>> work)
    {
        if (_busy) return; _busy = true; Root.IsHitTestVisible = false; ArrangeButton.IsEnabled = PutBackButton.IsEnabled = PutBackHome.IsEnabled = false; Cursor = Cursors.Wait; Say(doing);
        await System.Windows.Threading.Dispatcher.Yield(System.Windows.Threading.DispatcherPriority.Background);
        string words; try { words = await work(); } catch (Exception e) { words = Text.Failed(e.Message); }
        _busy = false; Root.IsHitTestVisible = true; ArrangeButton.IsEnabled = PutBackHome.IsEnabled = true; Cursor = null; Say(words);
        if (Preview.IsVisible) ShowPreview(false); else BuildLayouts();
    }

    // ---- notice bar ----
    void Say(string words, string? button = null, Action? act = null)
    {
        NoticeText.Text = words; _noticeAct = act; NoticeButton.Content = button; NoticeButton.Visibility = button is null ? Visibility.Collapsed : Visibility.Visible; Notice.Visibility = Visibility.Visible;
        UIElementAutomationPeer.CreatePeerForElement(NoticeText).RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
    }
    void OnNotice(object s, RoutedEventArgs e) => _noticeAct?.Invoke();

    /// <summary>Offers a redraw when the desktop icons no longer match the theme or the wallpaper.</summary>
    void CheckLook()
    {
        if (!_desk.HasLook || _busy) return;
        if (_settings.DrawnLook != Theme) Say(Text.ThemeChanged(Theme), Text.Redraw, RedrawIcons); else if (_desk.LookIsStale) Say(Text.WallpaperChanged, Text.Redraw, RedrawIcons);
    }

    static void Hide(UIElement e) => e.Visibility = Visibility.Collapsed;
    void OnClose(object s, RoutedEventArgs e) => Close();
    void OnMinimise(object s, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    void OnMaximise(object s, RoutedEventArgs e) => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
}
