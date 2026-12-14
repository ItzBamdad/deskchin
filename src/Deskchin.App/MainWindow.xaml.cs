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
using Deskchin.Shared;
using Deskchin.Shell;
using LayoutKind = Deskchin.Core.LayoutKind;
namespace Deskchin.App;

public partial class MainWindow : Window
{
    readonly Settings _settings; readonly Desk _desk;
    Choice _choice; int _screens = 1; bool _ready, _busy; Action? _noticeAct;

    /// <param name="desktop">The desktop to work on. Left out, it is the real one.</param>
    public MainWindow(Settings settings, IDesktop? desktop = null)
    {
        _settings = settings; _desk = new(settings, desktop ?? new WindowsDesktop(Settings.Folder)); Text.Fa = (settings.Language ?? CultureInfo.CurrentUICulture.TwoLetterISOLanguageName) == "fa";
        Look.Apply(settings.Theme, Text.Fa); InitializeComponent(); Fit(SystemParameters.WorkArea.Size);
        Map.PinToggled += i => { _desk.Pin(i.Id); ShowPreview(false); }; Map.Regrouped += (i, g) => Regroup(i, g, () => ShowPreview(true)); Canvas.Changed += ShowMaker;
        SourceInitialized += (_, _) => PaintFrame(); Loaded += (_, _) => Reload();
        StateChanged += (_, _) => Root.Margin = WindowState == WindowState.Maximized ? new(8) : new(0);                  // a maximised window hangs over the screen edge
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key != Key.Escape || _busy || Picker.IsVisible || Trouble.IsVisible) return; e.Handled = true;
            if (Maker.IsVisible) LeaveMaker(); else if (GroupScreen.IsVisible) LeaveGroups(); else ShowPicker();
        };
        Paint();
    }

    /// <summary>On a small screen, or a laptop with large display scaling, the window starts smaller and everything in it shrinks just enough to fit.</summary>
    internal void Fit(Size room)
    {
        var share = Math.Min(1, Math.Min(room.Width / MinWidth, room.Height / MinHeight)); if (share < 1) { Root.LayoutTransform = new ScaleTransform(share, share); MinWidth *= share; MinHeight *= share; }
        Width = Math.Min(Width, room.Width); Height = Math.Min(Height, room.Height);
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
        Question.Text = Text.Question; OnlyIcons.Content = Text.OnlyIcons; PutBackHome.Content = PutBackButton.Content = Text.PutBack; BackText.Text = Text.Back; AutomationProperties.SetName(BackButton, Text.Back); MapHint.Text = Text.MapHint; RetryButton.Content = Text.Retry; TroubleText.Text = Text.NoDesktop(Shared.Trouble.NotShown);
        PaintMaker(); PaintGroups(); MakeOwn.Content = Text.MakeOwn; GroupsButton.Content = Text.Groups; EditOwn.Content = Text.EditLayout; EditGroups.Content = Text.EditGroups; AutomationProperties.SetName(MonitorBox, Text.MonitorsHelp); MonitorBox.ToolTip = Text.MonitorsHelp;
        if (!_ready) return; BuildTabs(); BuildLayouts(); if (Preview.IsVisible) ShowPreview(false); else if (Maker.IsVisible) ShowMaker(); else if (GroupScreen.IsVisible) ShowGroups(); CheckLook();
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
        catch (Exception e) when (e is COMException or InvalidOperationException or InvalidCastException) { _ready = false; Only(Trouble); return; }
        _ready = true; _screens = Connected; BuildTabs(); Glow.Source = _desk.WallGlow.Shown(); LookSwitch.IsChecked = _desk.HasLook; BuildLayouts(); ShowPicker(); CheckLook();
    }

    Stage StageOf(int screens) => Stage.Of(_desk.State, screens);
    int Connected => _desk.State.Screens.Count;

    void BuildTabs() => Keep(MonitorTabs, () =>
    {
        for (var i = 1; i <= Math.Max(3, Connected); i++)
        {
            var n = i; var tab = new RadioButton { Style = (Style)FindResource("Segment"), Content = Text.Monitors(n), IsChecked = n == _screens, GroupName = "Monitors" }; AutomationProperties.SetAutomationId(tab, "Monitors" + n);
            tab.Checked += (_, _) => { _screens = n; BuildLayouts(); LayoutScroll.ScrollToTop(); }; MonitorTabs.Children.Add(tab);
        }
    });

    void BuildLayouts()
    {
        var any = _desk.State.Icons.Count > 0; Found.Text = !any ? Text.Empty : _screens > Connected ? Text.OnlyLooking(_screens, Connected) : Text.Found(_desk.State.Icons.Count);
        OnlyIcons.IsEnabled = MakeOwn.IsEnabled = GroupsButton.IsEnabled = any; PutBackHome.Visibility = _desk.CanPutBack ? Visibility.Visible : Visibility.Collapsed;
        LayoutGrid.Children.Clear(); if (!any) return; var stage = StageOf(_screens); LayoutGrid.Columns = _screens switch { 1 => 4, 2 => 3, _ => 2 };
        foreach (var own in _desk.Own.All.Where(p => p.Screens == _screens)) Add(new(null, own), own.Name, Text.OwnNote);
        foreach (var kind in Layouts.For(_screens)) { var (name, note) = Text.Layout(kind, _screens); Add(new(kind, null), name, note); }

        void Add(Choice choice, string name, string note)
        {
            var map = new DesktopMap(); map.Show(_desk, stage, _desk.Plan(choice, stage), Theme, null, false);
            var ring = new Border { CornerRadius = new(18), BorderThickness = new(3), BorderBrush = Brushes.Transparent, Padding = new(2), Child = map };
            var words = new StackPanel { Margin = new(6, 6, 6, 0) }; words.Children.Add(new TextBlock { Text = name, Style = (Style)FindResource("Head"), FontSize = 18, TextWrapping = TextWrapping.NoWrap, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new(0, 0, choice.Own is null ? 0 : 76, 0) });
            words.Children.Add(new TextBlock { Text = note, Style = (Style)FindResource("QuietText"), FontSize = 13.5, LineHeight = 21 });
            var all = new DockPanel { Background = Brushes.Transparent, LastChildFill = true }; DockPanel.SetDock(words, Dock.Bottom); all.Children.Add(words); all.Children.Add(ring);
            var button = new Button { Style = (Style)FindResource("Layout"), Content = all }; AutomationProperties.SetName(button, $"{name}. {note}");
            void Mark(bool on) => ring.BorderBrush = on ? (Brush)FindResource("Ink") : Brushes.Transparent;
            button.MouseEnter += (_, _) => { Mark(true); map.Play(); }; button.MouseLeave += (_, _) => Mark(button.IsKeyboardFocused); button.GotKeyboardFocus += (_, _) => { Mark(true); if (!button.IsMouseOver) map.Play(); }; button.LostKeyboardFocus += (_, _) => Mark(button.IsMouseOver);
            button.Click += (_, _) => Open(choice); var card = new System.Windows.Controls.Grid { Margin = new(5, 0, 5, 14), VerticalAlignment = VerticalAlignment.Top }; card.Children.Add(button);
            if (choice.Own is { } own)
            {
                var edit = new Button { Style = (Style)FindResource("SmallButton"), Content = Text.EditLayout, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom, Margin = new(0, 0, 6, 16) };
                AutomationProperties.SetName(edit, $"{Text.EditLayout}: {name}"); edit.Click += (_, _) => OpenMaker(own); card.Children.Add(edit);
            }
            LayoutGrid.Children.Add(card);
        }
    }

    /// <summary>Rebuilds a row of choices without losing the keyboard's place in it.</summary>
    static void Keep(Panel panel, Action build)
    {
        var at = panel.IsKeyboardFocusWithin ? panel.Children.Cast<UIElement>().ToList().FindIndex(c => c.IsKeyboardFocusWithin) : -1; panel.Children.Clear(); build();
        if (at >= 0 && panel.Children.Count > 0) { panel.UpdateLayout(); panel.Children[Math.Min(at, panel.Children.Count - 1)].Focus(); }
    }

    void Only(UIElement screen) { foreach (var s in new UIElement[] { Picker, Preview, Maker, GroupScreen, Trouble }) s.Visibility = s == screen ? Visibility.Visible : Visibility.Collapsed; }
    void ShowPicker() { Only(Picker); BuildLayouts(); }
    void OnBack(object s, RoutedEventArgs e) { Hide(Notice); ShowPicker(); CheckLook(); }
    void OnOnlyIcons(object s, RoutedEventArgs e) { LookSwitch.IsChecked = true; Open(default); }
    void OnRetry(object s, RoutedEventArgs e) => Reload();

    // ---- second screen ----
    void Open(Choice choice)
    {
        if (_busy) return; _choice = choice; Hide(Notice);
        try { _desk.Refresh(); } catch (Exception e) when (e is COMException or InvalidOperationException) { Reload(); return; }
        Only(Preview); ShowPreview(true); if (ArrangeButton.IsEnabled) ArrangeButton.Focus(); else BackButton.Focus();
    }

    void ShowPreview(bool play)
    {
        var screens = ScreensFor(_choice); var stage = StageOf(screens); EditOwn.Visibility = _choice.Own is null ? Visibility.Collapsed : Visibility.Visible;
        var (name, note) = _choice.Own is { } own ? (own.Name, Text.OwnNote) : _choice.Kind is { } k ? Text.Layout(k, screens) : Text.Keep; LayoutName.Text = name; LayoutNote.Text = note; ArrangeButton.Content = _choice.Keeps ? Text.ApplyLook : Text.Arrange; ArrangeButton.IsEnabled = stage.Real && !_busy;
        LookSwitch.Content = Text.LookSwitch(Theme); var (change, leave, admin) = _desk.LookCounts(); var on = LookSwitch.IsChecked == true; LookNote.Text = on ? Text.LookNote(change, leave, admin, _desk.LookShowsElsewhere) : ""; LookNote.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
        Map.Show(_desk, stage, _desk.Plan(_choice, stage), Theme, on ? Theme : null, play); PutBackButton.IsEnabled = _desk.CanPutBack && !_busy;

        GroupList.Children.Clear();
        foreach (var g in stage.Icons.GroupBy(i => i.Group).OrderBy(g => g.First().Rank))
        {
            var row = new DockPanel { Margin = new(0, 0, 0, 5) }; var count = new TextBlock { Text = Text.N(g.Count()), FontSize = 14.5, Foreground = (Brush)FindResource("Quiet") }; DockPanel.SetDock(count, Dock.Right); row.Children.Add(count);
            row.Children.Add(new TextBlock { Text = _desk.NameOf(g.Key), FontSize = 14.5 }); row.ToolTip = string.Join("\n", g.Select(i => i.Name)); GroupList.Children.Add(row);
        }
        var state = _desk.State; var stay = Staying(_choice, stage);
        WindowsNote.Text = !stage.Real ? Text.OnlyLooking(screens, Connected) : _choice.Keeps ? "" : string.Join(" ", new[] { stay > 0 ? Text.StayPut(stay) : "", state.AutoArrange ? Text.AutoArrangeNote : _choice.Freeform && state.SnapToGrid ? Text.SnapNote(state.FixedGrid) : "" }.Where(t => t.Length > 0)); WindowsNote.Visibility = WindowsNote.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>How many monitors a choice is for. Keeping today's places concerns all of them.</summary>
    int ScreensFor(Choice c) => c.Keeps ? Connected : c.Own?.Screens ?? _screens;
    static int Staying(Choice c, Stage stage) => c.Own is { } own ? Layouts.Count(own, stage.Icons, stage.Grids).Staying : 0;

    void OnLookSwitch(object s, RoutedEventArgs e) { if (_ready && Preview.IsVisible && !_busy) ShowPreview(false); }

    async void OnArrange(object s, RoutedEventArgs e) => await Run(Text.Working, async () =>
    {
        var look = LookSwitch.IsChecked == true ? Theme : (IconLook?)null; var had = _desk.HasLook; var choice = _choice; var screens = ScreensFor(choice); var r = await _desk.Arrange(choice, screens, look); LookSwitch.IsChecked = _desk.HasLook;
        var stage = StageOf(screens); var words = choice.Keeps ? "" : Text.Done(stage.Icons.Count(i => !i.Pinned) - Staying(choice, stage) - r.Stuck, r.Stuck);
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
