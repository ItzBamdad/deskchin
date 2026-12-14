using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Styling;
using Deskchin.Core;
using Deskchin.Platforms;
using Deskchin.Render;
using Deskchin.Shared;
using LayoutKind = Deskchin.Core.LayoutKind;
namespace Deskchin.Ui;

public partial class MainWindow : Window
{
    readonly Settings _settings; readonly Desk _desk;
    Choice _choice; int _screens = 1; bool _ready, _busy, _reading, _painting; DateTime _lastRead; Action? _noticeAct;

    /// <summary>For the XAML previewer.</summary>
    public MainWindow() : this(new(), App.Desktop) { }

    public MainWindow(Settings settings, IDesktop desktop)
    {
        _settings = settings; _desk = new(settings, desktop); Text.Fa = (settings.Language ?? CultureInfo.CurrentUICulture.TwoLetterISOLanguageName) == "fa";
        Look.Apply(settings.Theme, Text.Fa); InitializeComponent();
        Opened += (_, _) => { if (Screens.ScreenFromWindow(this) is { } on) { var room = on.WorkingArea.Size.ToSize(on.Scaling); if (Width > room.Width || Height > room.Height) { Width = Math.Max(MinWidth, Math.Min(Width, room.Width)); Height = Math.Max(MinHeight, Math.Min(Height, room.Height)); Position = on.WorkingArea.Position; } } };
        if (OperatingSystem.IsMacOS())
        {
            // The header takes the place of the title bar. The three round buttons stay in the left corner, whatever the language.
            ExtendClientAreaToDecorationsHint = true; ExtendClientAreaTitleBarHeightHint = 64;
            Header.PointerPressed += (_, e) => { if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) BeginMoveDrag(e); }; Header.DoubleTapped += (_, _) => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        }
        GlassChoice.IsCheckedChanged += (_, _) => OnTheme(); GraphiteChoice.IsCheckedChanged += (_, _) => OnTheme(); LookSwitch.IsCheckedChanged += (_, _) => { if (_ready && Preview.IsVisible && !_busy) ShowPreview(false); };
        Map.PinToggled += i => { _desk.Pin(i.Id); ShowPreview(false); }; Map.Regrouped += (i, g) => Regroup(i, g, () => ShowPreview(true)); Canvas.Changed += ShowMaker;
        Opened += (_, _) => { _ = Task.Run(() => DesktopMap.LessMotion = Platform.LessMotion(Text.On)); Reload(); }; Activated += (_, _) => { if (_ready && !_busy && DateTime.UtcNow - _lastRead > TimeSpan.FromSeconds(3)) Follow(); };
        AddHandler(KeyDownEvent, (_, e) =>
        {
            if (_busy) { e.Handled = true; return; } if (e.Key != Key.Escape || Picker.IsVisible || TroubleScreen.IsVisible) return; e.Handled = true;
            if (Maker.IsVisible) LeaveMaker(); else if (GroupScreen.IsVisible) LeaveGroups(); else ShowPicker();
        }, RoutingStrategies.Tunnel);
        Paint();
    }

    IconLook Now => _settings.Theme;
    static ControlTheme Style(string name) => (ControlTheme)Application.Current!.Resources[name]!;

    // ---- language and theme ----
    void Paint()
    {
        _painting = true; Look.Apply(Now, Text.Fa); Root.FlowDirection = Text.Fa ? FlowDirection.RightToLeft : FlowDirection.LeftToRight; Title = Text.AppName;
        if (OperatingSystem.IsMacOS()) Header.Margin = Text.Fa ? new(0, 0, 44, 0) : new(44, 0, 0, 0);
        var mark = Look.Mark(Now); Mark.Source = mark; Icon = new(mark); Wordmark.Source = Look.Wordmark(Text.Fa); Wordmark.Height = Text.Fa ? 31 : 24; Wordmark.Margin = Text.Fa ? new(12, 7, 12, 0) : new(12, 0, 12, 0);
        GlassChoice.Content = Text.Theme(IconLook.Glass); GraphiteChoice.Content = Text.Theme(IconLook.Graphite); GlassChoice.IsChecked = Now == IconLook.Glass; GraphiteChoice.IsChecked = Now == IconLook.Graphite; AutomationProperties.SetName(ThemeBox, Text.ThemeHelp);
        LanguageButton.Content = Text.Language; ToolTip.SetTip(LanguageButton, Text.LanguageHelp);
        Question.Text = Text.Question; OnlyIcons.Content = Text.OnlyIcons; PutBackHome.Content = PutBackButton.Content = Text.PutBack; BackText.Text = Text.Back; AutomationProperties.SetName(BackButton, Text.Back); MapHint.Text = Text.MapHint; RetryButton.Content = Text.Retry; _painting = false;
        PaintMaker(); PaintGroups(); MakeOwn.Content = Text.MakeOwn; GroupsButton.Content = Text.Groups; EditOwn.Content = Text.EditLayout; EditGroups.Content = Text.EditGroups; AutomationProperties.SetName(MonitorBox, Text.MonitorsHelp); ToolTip.SetTip(MonitorBox, Text.MonitorsHelp);
        if (!_ready) { PaintTrouble(); return; }
        BuildTabs(); BuildLayouts(); if (Preview.IsVisible) ShowPreview(false); else if (Maker.IsVisible) ShowMaker(); else if (GroupScreen.IsVisible) ShowGroups(); CheckLook();
    }

    void OnLanguage(object? s, RoutedEventArgs e) { Text.Fa = !Text.Fa; _settings.Language = Text.Fa ? "fa" : "en"; _settings.Save(); Hide(Notice); Paint(); }
    void OnTheme() { var chosen = GlassChoice.IsChecked == true ? IconLook.Glass : IconLook.Graphite; if (_painting || GlassChoice.IsChecked == GraphiteChoice.IsChecked || chosen == Now) return; _settings.Theme = chosen; _settings.Save(); Hide(Notice); Paint(); }

    // ---- reading the desktop ----
    Trouble? _why;
    void PaintTrouble() { TroubleText.Text = _why is { } w ? Text.NoDesktop(w) : Text.Reading; RetryButton.IsVisible = _why is not null; }

    /// <summary>Starts over with a fresh look at the desktop. Finder may take a second, so the window says so meanwhile.</summary>
    async void Reload()
    {
        if (_reading) return; _ready = false; _why = null; PaintTrouble(); Only(TroubleScreen); if (await Fetch() is null) return;
        _ready = true; _screens = Connected; BuildTabs(); LookSwitch.IsChecked = _desk.HasLook; ShowPicker(); CheckLook();
    }

    /// <summary>The user was somewhere else and may have moved things on the desktop.</summary>
    async void Follow()
    {
        if (await Fetch() != true || _busy) return; _screens = Math.Min(_screens, Math.Max(3, Connected)); BuildTabs();
        if (Preview.IsVisible) ShowPreview(false); else if (Maker.IsVisible) { _making = StageOf(_making!.Screens.Count); ShowMaker(); } else if (GroupScreen.IsVisible) ShowGroups(); else BuildLayouts();
        CheckLook();
    }

    /// <returns>Whether anything changed, or null when the desktop could not be read. Then the trouble screen is up.</returns>
    async Task<bool?> Fetch()
    {
        if (_reading) return false; _reading = true;
        try { var show = await Task.Run(_desk.Read); if (_busy) return false; var changed = show(); Glow.Source = _desk.WallGlow.Shown(); return changed; }
        catch (Exception e) when (e is DesktopException or InvalidOperationException or IOException or UnauthorizedAccessException) { if (_busy) return false; _ready = false; _why = (e as DesktopException)?.Why ?? Shared.Trouble.Unknown; PaintTrouble(); Only(TroubleScreen); return null; }
        finally { _reading = false; _lastRead = DateTime.UtcNow; }
    }

    // ---- first screen ----
    Stage StageOf(int screens) => Stage.Of(_desk.State, screens);
    int Connected => _desk.State.Screens.Count;

    void BuildTabs() => Keep(MonitorTabs, () =>
    {
        for (var i = 1; i <= Math.Max(3, Connected); i++)
        {
            var n = i; var tab = new RadioButton { Theme = Style("Segment"), Content = Text.Monitors(n), IsChecked = n == _screens, GroupName = "Monitors" }; AutomationProperties.SetAutomationId(tab, "Monitors" + n);
            tab.IsCheckedChanged += (_, _) => { if (tab.IsChecked != true || _screens == n) return; _screens = n; BuildLayouts(); LayoutScroll.Offset = default; }; MonitorTabs.Children.Add(tab);
        }
    });

    void BuildLayouts()
    {
        var any = _desk.State.Icons.Count > 0; Found.Text = !any ? Text.Empty : _screens > Connected ? Text.OnlyLooking(_screens, Connected) : Text.Found(_desk.State.Icons.Count);
        OnlyIcons.IsEnabled = MakeOwn.IsEnabled = GroupsButton.IsEnabled = any; PutBackHome.IsVisible = _desk.CanPutBack;
        LayoutGrid.Children.Clear(); if (!any) return; var stage = StageOf(_screens); LayoutGrid.Columns = _screens switch { 1 => 4, 2 => 3, _ => 2 };
        foreach (var own in _desk.Own.All.Where(p => p.Screens == _screens)) Add(new(null, own), own.Name, Text.OwnNote);
        foreach (var kind in Layouts.For(_screens)) { var (name, note) = Text.Layout(kind, _screens); Add(new(kind, null), name, note); }

        void Add(Choice choice, string name, string note)
        {
            var map = new DesktopMap(); map.Show(_desk, stage, _desk.Plan(choice, stage), Now, null, false);
            var ring = new Border { CornerRadius = new(18), BorderThickness = new(3), BorderBrush = Brushes.Transparent, Padding = new(2), Child = map };
            var words = new StackPanel { Margin = new(6, 6, 6, 0) }; words.Children.Add(new TextBlock { Text = name, Classes = { "head" }, FontSize = 18, TextWrapping = TextWrapping.NoWrap, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new(0, 0, choice.Own is null ? 0 : 76, 0) });
            words.Children.Add(new TextBlock { Text = note, Classes = { "quiet" }, FontSize = 13.5, LineHeight = 21 });
            var all = new DockPanel { Background = Brushes.Transparent }; DockPanel.SetDock(words, Dock.Bottom); all.Children.Add(words); all.Children.Add(ring);
            var button = new Button { Theme = Style("Layout"), Content = all }; AutomationProperties.SetName(button, $"{name}. {note}");
            void Mark(bool on) => ring.BorderBrush = on ? Look.Brush("Ink") : Brushes.Transparent;
            button.PointerEntered += (_, _) => { Mark(true); map.Play(); }; button.PointerExited += (_, _) => Mark(button.IsFocused); button.GotFocus += (_, _) => { Mark(true); if (!button.IsPointerOver) map.Play(); }; button.LostFocus += (_, _) => Mark(button.IsPointerOver);
            button.Click += (_, _) => Open(choice); var card = new Panel { Margin = new(5, 0, 5, 14), VerticalAlignment = Avalonia.Layout.VerticalAlignment.Top }; card.Children.Add(button);
            if (choice.Own is { } own)
            {
                var edit = new Button { Theme = Style("SmallButton"), Content = Text.EditLayout, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Bottom, Margin = new(0, 0, 6, 16) };
                AutomationProperties.SetName(edit, $"{Text.EditLayout}: {name}"); edit.Click += (_, _) => OpenMaker(own); card.Children.Add(edit);
            }
            LayoutGrid.Children.Add(card);
        }
    }

    /// <summary>Rebuilds a row of choices without losing the keyboard's place in it.</summary>
    static void Keep(Panel panel, Action build)
    {
        var at = panel.IsKeyboardFocusWithin ? panel.Children.ToList().FindIndex(c => c.IsKeyboardFocusWithin) : -1; panel.Children.Clear(); build();
        if (at >= 0 && panel.Children.Count > 0) { panel.UpdateLayout(); panel.Children[Math.Min(at, panel.Children.Count - 1)].Focus(NavigationMethod.Directional); }
    }

    void Only(Control screen) { foreach (var s in new Control[] { Picker, Preview, Maker, GroupScreen, TroubleScreen }) s.IsVisible = s == screen; }
    void ShowPicker() { Only(Picker); BuildLayouts(); }
    void OnBack(object? s, RoutedEventArgs e) { Hide(Notice); ShowPicker(); CheckLook(); }
    void OnOnlyIcons(object? s, RoutedEventArgs e) { LookSwitch.IsChecked = true; Open(default); }
    void OnRetry(object? s, RoutedEventArgs e) => Reload();

    // ---- second screen ----
    void Open(Choice choice)
    {
        if (_busy) return; _choice = choice; Hide(Notice); Only(Preview); ShowPreview(true); if (ArrangeButton.IsEnabled) ArrangeButton.Focus(); else BackButton.Focus();
    }

    void ShowPreview(bool play)
    {
        var screens = ScreensFor(_choice); var stage = StageOf(screens); EditOwn.IsVisible = _choice.Own is not null;
        var (name, note) = _choice.Own is { } own ? (own.Name, Text.OwnNote) : _choice.Kind is { } k ? Text.Layout(k, screens) : Text.Keep; LayoutName.Text = name; LayoutNote.Text = note; ArrangeButton.Content = _choice.Keeps ? Text.ApplyLook : Text.Arrange;
        LookSwitch.Content = Text.LookSwitch(Now); var (change, leave, admin) = _desk.LookCounts(); var on = LookSwitch.IsChecked == true; LookNote.Text = on ? Text.LookNote(change, leave, admin, _desk.LookShowsElsewhere) : ""; LookNote.IsVisible = on;
        ArrangeButton.IsEnabled = stage.Real && !_busy && !(_choice.Keeps && on && change == 0);
        Map.Show(_desk, stage, _desk.Plan(_choice, stage), Now, on ? Now : null, play); PutBackButton.IsEnabled = _desk.CanPutBack && !_busy;

        GroupList.Children.Clear();
        foreach (var g in stage.Icons.GroupBy(i => i.Group).OrderBy(g => g.First().Rank))
        {
            var row = new DockPanel { Margin = new(0, 0, 0, 5), Background = Brushes.Transparent }; var count = new TextBlock { Text = Text.N(g.Count()), FontSize = 14.5, Foreground = Look.Brush("Quiet") }; DockPanel.SetDock(count, Dock.Right); row.Children.Add(count);
            row.Children.Add(new TextBlock { Text = _desk.NameOf(g.Key), FontSize = 14.5 }); ToolTip.SetTip(row, string.Join("\n", g.Take(25).Select(i => i.Name)) + (g.Count() > 25 ? "\n…" : "")); GroupList.Children.Add(row);
        }
        var state = _desk.State; var stay = Staying(_choice, stage);
        SystemNote.Text = !stage.Real ? Text.OnlyLooking(screens, Connected) : _choice.Keeps ? "" : string.Join(" ", new[] { stay > 0 ? Text.StayPut(stay) : "", state.AutoArrange ? Text.AutoArrangeNote : _choice.Freeform && state.SnapToGrid ? Text.SnapNote(state.FixedGrid) : "" }.Where(t => t.Length > 0)); SystemNote.IsVisible = SystemNote.Text.Length > 0;
    }

    /// <summary>How many monitors a choice is for. Keeping today's places concerns all of them.</summary>
    int ScreensFor(Choice c) => c.Keeps ? Connected : c.Own?.Screens ?? _screens;
    static int Staying(Choice c, Stage stage) => c.Own is { } own ? Layouts.Count(own, stage.Icons, stage.Grids).Staying : 0;

    async void OnArrange(object? s, RoutedEventArgs e) => await Run(Text.Working, async () =>
    {
        var look = LookSwitch.IsChecked == true ? Now : (IconLook?)null; var had = _desk.HasLook; var choice = _choice; var screens = ScreensFor(choice); var r = await Task.Run(() => _desk.Arrange(choice, screens, look)); LookSwitch.IsChecked = _desk.HasLook;
        var stage = StageOf(screens); var words = choice.Keeps ? "" : Text.Done(stage.Icons.Count(i => !i.Pinned) - Staying(choice, stage) - r.Stuck, r.Stuck);
        if (r.Look is { Done: > 0 } l && (look is not null || had)) words += " " + (look is null ? Text.Restored : Text.Drawn(l.Done)); if (r.Look is { Refused: > 0 and var no }) words += " " + Text.Refused(no);
        return words.Trim();
    });

    async void OnPutBack(object? s, RoutedEventArgs e) => await Run(Text.Working, async () =>
    {
        var r = await Task.Run(_desk.PutBack); LookSwitch.IsChecked = _desk.HasLook; return r.Look is { Refused: > 0 and var no } ? Text.Refused(no) : Text.Restored;
    });

    async void RedrawIcons() => await Run(Text.Drawing, async () => { var r = await Task.Run(() => _desk.Draw(Now)); return Text.Drawn(r.Done) + (r.Refused > 0 ? " " + Text.Refused(r.Refused) : ""); });

    /// <summary>Runs one change to the desktop away from the window. Whatever goes wrong, the window stays usable and says what happened.</summary>
    async Task Run(string doing, Func<Task<string>> work)
    {
        if (_busy) return; _busy = true; Root.IsHitTestVisible = false; ArrangeButton.IsEnabled = PutBackButton.IsEnabled = PutBackHome.IsEnabled = false; Cursor = Wait; Say(doing);
        while (_reading) await Task.Delay(50);
        string words; try { words = await work(); } catch (DesktopException e) when (e.Why != Shared.Trouble.Unknown) { words = Text.NoDesktop(e.Why); } catch (Exception e) { words = Text.Failed(e.Message); }
        _busy = false; _lastRead = DateTime.UtcNow; Root.IsHitTestVisible = true; ArrangeButton.IsEnabled = PutBackHome.IsEnabled = true; Cursor = null; Say(words);
        Glow.Source = _desk.WallGlow.Shown(); if (Preview.IsVisible) ShowPreview(false); else BuildLayouts();
    }
    static readonly Cursor Wait = new(StandardCursorType.Wait);

    // ---- notice bar ----
    void Say(string words, string? button = null, Action? act = null) { NoticeText.Text = words; _noticeAct = act; NoticeButton.Content = button; NoticeButton.IsVisible = button is not null; Notice.IsVisible = true; }
    void OnNotice(object? s, RoutedEventArgs e) => _noticeAct?.Invoke();

    /// <summary>Offers a redraw when the desktop icons no longer match the theme or the wallpaper.</summary>
    void CheckLook()
    {
        if (!_desk.HasLook || _busy) return;
        if (_settings.DrawnLook != Now) Say(Text.ThemeChanged(Now), Text.Redraw, RedrawIcons); else if (_desk.LookIsStale) Say(Text.WallpaperChanged, Text.Redraw, RedrawIcons);
    }

    internal IReadOnlyCollection<string> SavedPins => _settings.Pinned;
    internal void LookAgain() => Follow();

    static void Hide(Control e) => e.IsVisible = false;
}
