using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Deskchin.Core;
using Deskchin.Shared;
using Grid = System.Windows.Controls.Grid;
namespace Deskchin.App;

/// <summary>The screen where the user decides which icons belong together, and in which order groups are placed.</summary>
public partial class MainWindow
{
    const string IconData = "Deskchin.Icon"; bool _groupsFromPreview;

    void OnGroups(object s, RoutedEventArgs e) { Hide(Notice); _groupsFromPreview = Preview.IsVisible; Only(GroupScreen); ShowGroups(); BoardScroll.ScrollToTop(); }
    void OnGroupsDone(object s, RoutedEventArgs e) => LeaveGroups();
    void LeaveGroups() { Hide(Notice); if (_groupsFromPreview) { Only(Preview); ShowPreview(true); } else ShowPicker(); }

    void PaintGroups()
    {
        GroupsTitle.Text = Text.Groups; GroupsHint.Text = Text.GroupsHint; GroupsDone.Content = Text.DoneButton; NewGroupButton.Content = Text.NewGroup; EmptyLabel.Text = Text.EmptyGroups;
        AutomationProperties.SetName(NewGroupBox, Text.GroupNameLabel); NewGroupBox.Tag = Text.GroupNameHint;
    }

    void ShowGroups()
    {
        Board.Children.Clear(); Board.RowDefinitions.Clear(); EmptyBoard.Children.Clear();
        var by = _desk.State.Icons.ToLookup(i => i.Group); var all = _desk.Groups.All(); var shown = all.Where(g => by.Contains(g) || Rules(g).Count > 0 || IsOwn(g)).ToList();
        for (var n = 0; n < shown.Count; n++)
        {
            if (n % 3 == 0) Board.RowDefinitions.Add(new() { Height = GridLength.Auto });
            var card = Card(shown[n], by[shown[n]].OrderBy(i => i.Name, StringComparer.CurrentCultureIgnoreCase).ToList(), n > 0 ? shown[n - 1] : null, n < shown.Count - 1 ? shown[n + 1] : null);
            Grid.SetRow(card, n / 3); Grid.SetColumn(card, n % 3); Board.Children.Add(card);
        }
        foreach (var g in all.Except(shown))
        {
            var b = new Border { Background = (Brush)FindResource("Fill"), BorderBrush = Brushes.Transparent, BorderThickness = new(2), CornerRadius = new(12), Padding = new(13, 7, 13, 7), Margin = new(0, 0, 8, 8), Child = new TextBlock { Text = _desk.NameOf(g), FontSize = 13.5 } };
            Accept(b, g); EmptyBoard.Children.Add(b);
        }
        EmptyLabel.Visibility = EmptyBoard.Children.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    bool IsOwn(string g) => _desk.Groups.Own.Exists(o => o.Id == g);
    List<string> Rules(string g) => _desk.Groups.Types.Where(t => t.Value == g).Select(t => t.Key).Order().ToList();

    Border Card(string id, List<DesktopIcon> icons, string? before, string? after)
    {
        var name = _desk.NameOf(id); var head = new DockPanel { Margin = new(0, 0, 0, 8) }; var body = new StackPanel(); body.Children.Add(head);
        if (IsOwn(id)) Tool("M0,0 L9,9 M9,0 L0,9", Text.DeleteGroup, () => { _desk.Groups.Remove(id); _desk.GroupsChanged(); ShowGroups(); });
        Tool("M0,0 L5,5 L0,10", Text.Later, after is null ? null : () => Move(after, true)); Tool("M5,0 L0,5 L5,10", Text.Earlier, before is null ? null : () => Move(before, false));
        var count = new TextBlock { Text = Text.N(icons.Count), Foreground = (Brush)FindResource("Quiet"), FontSize = 14, VerticalAlignment = VerticalAlignment.Center, Margin = new(8, 0, 4, 0) }; DockPanel.SetDock(count, Dock.Right); head.Children.Add(count);
        if (IsOwn(id))
        {
            var box = new TextBox { Style = (Style)FindResource("Field"), Text = name, Height = 32, Padding = new(8, 0, 8, 0), FontWeight = FontWeights.SemiBold }; AutomationProperties.SetName(box, Text.GroupNameLabel); head.Children.Add(box);
            void Rename() { if (box.Text.Trim() is { Length: > 0 } n && n != name) { _desk.Groups.Rename(id, n); _desk.GroupsChanged(); name = n; } else box.Text = name; }
            box.LostKeyboardFocus += (_, _) => Rename(); box.KeyDown += (_, e) => { if (e.Key != Key.Enter) return; Rename(); e.Handled = true; };
        }
        else head.Children.Add(new TextBlock { Text = name, FontSize = 16, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, TextWrapping = TextWrapping.NoWrap });

        if (icons.Count == 0) body.Children.Add(new TextBlock { Text = Text.EmptyGroup, Style = (Style)FindResource("QuietText"), Margin = new(0, 8, 0, 14) });
        else { var wrap = new WrapPanel(); foreach (var i in icons) wrap.Children.Add(Item(i)); body.Children.Add(wrap); }
        if (Rules(id) is { Count: > 0 } rules)
        {
            var wrap = new WrapPanel { Margin = new(0, 8, 0, 0) }; body.Children.Add(wrap);
            foreach (var t in rules)
            {
                var b = new Button { Style = (Style)FindResource("SmallButton"), Content = Text.TypeRule(t) + "  ×", ToolTip = Text.DropRule }; AutomationProperties.SetName(b, $"{Text.TypeRule(t)}. {Text.DropRule}");
                b.Click += (_, _) => { _desk.RegroupType(t, null); ShowGroups(); }; wrap.Children.Add(b);
            }
        }
        var card = new Border { Background = (Brush)FindResource("Fill"), BorderBrush = Brushes.Transparent, BorderThickness = new(2), CornerRadius = new(18), Padding = new(16, 12, 12, 12), Margin = new(6), Child = body }; AutomationProperties.SetName(card, name); Accept(card, id); return card;

        void Move(string neighbour, bool behind) { _desk.Groups.Place(id, neighbour, behind); _desk.GroupsChanged(); ShowGroups(); }
        void Tool(string shape, string hint, Action? act)
        {
            var b = new Button { Style = (Style)FindResource("Caption"), Width = 28, Height = 28, Tag = Geometry.Parse(shape), ToolTip = hint, IsEnabled = act is not null, Opacity = act is null ? .3 : 1 };
            AutomationProperties.SetName(b, $"{hint} ({name})"); b.Click += (_, _) => act?.Invoke(); DockPanel.SetDock(b, Dock.Right); head.Children.Add(b);
        }
    }

    Button Item(DesktopIcon icon)
    {
        var face = new StackPanel { Width = 74, Margin = new(0, 6, 0, 4) }; face.Children.Add(new Image { Source = _desk.Image(icon.Id).Shown(), Width = 36, Height = 36, FlowDirection = FlowDirection.LeftToRight });
        face.Children.Add(new TextBlock { Text = icon.Name, FontSize = 11.5, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.NoWrap, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new(3, 5, 3, 0), FlowDirection = icon.Name.Any(c => c is >= '\u0590' and <= '\u08ff') ? FlowDirection.RightToLeft : FlowDirection.LeftToRight });
        var b = new Button { Style = (Style)FindResource("Soft"), Background = Brushes.Transparent, Height = double.NaN, Padding = new(0), Content = face, ToolTip = icon.Name }; AutomationProperties.SetName(b, $"{icon.Name}, {_desk.NameOf(icon.Group)}"); Point? from = null;
        b.Click += (_, _) =>
        {
            var menu = new ContextMenu { PlacementTarget = b, FlowDirection = Root.FlowDirection, Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom };
            GroupMenu.Fill(menu, _desk, icon, g => Regroup(icon, g, ShowGroups)); menu.IsOpen = true;
        };
        b.PreviewMouseLeftButtonDown += (_, e) => from = e.GetPosition(this);
        b.PreviewMouseMove += (_, e) =>
        {
            if (from is not { } a || e.LeftButton != MouseButtonState.Pressed) return; var d = e.GetPosition(this) - a;
            if (Math.Abs(d.X) < SystemParameters.MinimumHorizontalDragDistance && Math.Abs(d.Y) < SystemParameters.MinimumVerticalDragDistance) return;
            from = null; b.ReleaseMouseCapture(); b.Opacity = .4; DragDrop.DoDragDrop(b, new DataObject(IconData, icon.Id), DragDropEffects.Move); b.Opacity = 1;
        };
        return b;
    }

    /// <summary>Lets icons be dropped on a group.</summary>
    void Accept(Border card, string group)
    {
        card.AllowDrop = true; void Mark(bool on) => card.BorderBrush = on ? (Brush)FindResource("Ink") : Brushes.Transparent;
        card.DragOver += (_, e) => { var ours = e.Data.GetDataPresent(IconData); e.Effects = ours ? DragDropEffects.Move : DragDropEffects.None; Mark(ours); e.Handled = true; }; card.DragLeave += (_, _) => Mark(false);
        card.Drop += (_, e) => { Mark(false); e.Handled = true; if (e.Data.GetData(IconData) is string id && _desk.State.Icons.FirstOrDefault(i => i.Id == id) is { } icon && icon.Group != group) Regroup(icon, group, ShowGroups); };
    }

    /// <summary>A long board scrolls by itself while an icon is dragged near its top or bottom.</summary>
    void OnBoardDrag(object s, DragEventArgs e)
    {
        var y = e.GetPosition(BoardScroll).Y; var step = y < 50 ? -12 : y > BoardScroll.ActualHeight - 50 ? 12 : 0; if (step != 0) BoardScroll.ScrollToVerticalOffset(BoardScroll.VerticalOffset + step);
    }

    /// <summary>Moves one icon to another group. For a file it then offers the same for every file of its type.</summary>
    void Regroup(DesktopIcon icon, string? group, Action show)
    {
        _desk.Regroup(icon.Id, group); show(); var now = _desk.State.Icons.First(i => i.Id == icon.Id).Group; var words = Text.Moved(icon.Name, _desk.NameOf(now));
        if (group is null || Classifier.FileType(icon) is not { } type || _desk.Groups.Types.GetValueOrDefault(type) == group) { Say(words); return; }
        Say(words, Text.AllOfType(type), () => { _desk.RegroupType(type, group); Hide(Notice); if (GroupScreen.IsVisible) ShowGroups(); else if (Preview.IsVisible) ShowPreview(true); });
    }

    void OnNewGroupKey(object s, KeyEventArgs e) { if (e.Key == Key.Enter) { OnNewGroup(s, e); e.Handled = true; } }
    void OnNewGroup(object s, RoutedEventArgs e)
    {
        if (NewGroupBox.Text.Trim().Length == 0) { NewGroupBox.Focus(); return; }
        _desk.Groups.Add(NewGroupBox.Text); NewGroupBox.Clear(); _desk.GroupsChanged(); ShowGroups(); BoardScroll.ScrollToTop();
    }
}
