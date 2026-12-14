using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Deskchin.Core;
using Deskchin.Shared;
using Grid = Deskchin.Core.Grid;
namespace Deskchin.App;

/// <summary>The screen where the user builds a layout of their own.</summary>
public partial class MainWindow
{
    Preset? _editing; Stage? _making; string _draftId = "", _draftName = "";

    void OnMakeOwn(object s, RoutedEventArgs e) => OpenMaker(null);
    void OnEditOwn(object s, RoutedEventArgs e) { if (_choice.Own is { } own) OpenMaker(own); }

    /// <param name="from">An existing layout, or null for a new one.</param>
    /// <param name="draft">Unsaved work to pick up again.</param>
    void OpenMaker(Preset? from, Preset? draft = null)
    {
        Hide(Notice); _editing = from; var start = draft ?? from; _draftId = start?.Id ?? Guid.NewGuid().ToString("N")[..8]; _making = StageOf(start?.Screens ?? _screens);
        LayoutNameBox.Text = start?.Name ?? (_draftName = Text.DefaultName(_desk.Own.All.Count + 1));
        Only(Maker); Canvas.Edit(MakerMap, _making, start?.Areas ?? []); PaintMaker(); ShowMaker(); Canvas.Focus();
    }

    Preset Draft() => new(_draftId, LayoutNameBox.Text.Trim() is { Length: > 0 } n ? n : _draftName, _making!.Screens.Count, Canvas.Areas.ToList());

    void PaintMaker()
    {
        var fresh = Text.DefaultName(_desk.Own.All.Count + 1); if (LayoutNameBox.Text == _draftName) LayoutNameBox.Text = fresh; _draftName = fresh;      // an untouched name follows the language
        MakerHint.Text = Text.MakerHint; NameLabel.Text = Text.LayoutNameLabel; AutomationProperties.SetName(LayoutNameBox, Text.LayoutNameLabel); QuickLabel.Text = Text.QuickAreas; AreasLabel.Text = Text.Areas; WhatLabel.Text = Text.WhatGoesHere; FillLabel.Text = Text.HowToFill;
        MakerTitle.Text = _editing is null ? Text.NewLayout : Text.EditLayout; SaveLayout.Content = Text.Save; CancelLayout.Content = Text.Cancel; DeleteLayout.Content = Text.Delete; DeleteLayout.Visibility = _editing is null ? Visibility.Collapsed : Visibility.Visible; RemoveArea.Content = Text.RemoveArea;
        Keep(QuickPanel, () =>
        {
            Quick(Text.Left, "QuickLeft", g => (0, 0, 1, g.Rows), Fill.Start);
            Quick(Text.Top, "QuickTop", g => (Math.Min(1, g.Columns - 1), 0, Math.Max(1, g.Columns - 2), 1), Fill.Centre);
            Quick(Text.Middle, "QuickMiddle", g => (g.Columns / 4, g.Rows / 4, Math.Max(1, g.Columns / 2), Math.Max(1, g.Rows / 2)), Fill.Centre);
            Quick(Text.Bottom, "QuickBottom", g => (Math.Min(1, g.Columns - 1), g.Rows - 1, Math.Max(1, g.Columns - 2), 1), Fill.Centre);
            Quick(Text.Right, "QuickRight", g => (g.Columns - 1, 0, 1, g.Rows), Fill.Start);
        });

        void Quick(string name, string id, Func<Grid, (int Column, int Row, int Columns, int Rows)> where, Fill fill)
        {
            var b = new Button { Style = (Style)FindResource("SmallButton"), Content = name }; AutomationProperties.SetAutomationId(b, id); QuickPanel.Children.Add(b);
            b.Click += (_, _) =>
            {
                if (_making is not { } m) return; var n = Math.Clamp(Canvas.Screen, 0, m.Screens.Count - 1); var g = m.Grids[n]; var (c, r, w, h) = where(g);
                Canvas.Add(PresetArea.Of(n, g, c, r, w, h) with { Fill = fill });
            };
        }
    }

    /// <summary>Redraws the desktop with the areas as they are now, and the choices for the selected one.</summary>
    void ShowMaker()
    {
        if (_making is not { } stage) return; var draft = Draft(); var (each, staying) = Layouts.Count(draft, stage.Icons, stage.Grids); var n = Canvas.Selected; var many = stage.Screens.Count > 1;
        MakerMap.Show(_desk, stage, _desk.Plan(new(null, draft), stage), Theme, null, false); SaveLayout.IsEnabled = draft.Areas.Count > 0;
        Keep(AreaPanel, () => { for (var i = 0; i < draft.Areas.Count; i++) { var k = i; AreaPanel.Children.Add(Chip(Text.AreaName(k + 1) + (many ? $" ({Text.Monitor(draft.Areas[k].Screen + 1)})" : ""), k == n, () => Canvas.Select(k))); } });
        AreasLabel.Visibility = AreaPanel.Visibility = draft.Areas.Count > 0 ? Visibility.Visible : Visibility.Collapsed; AreaDetails.Visibility = n >= 0 ? Visibility.Visible : Visibility.Collapsed;
        StayNote.Text = draft.Areas.Count == 0 ? Text.MakerStart : staying > 0 ? Text.StayPut(staying) : ""; StayNote.Visibility = StayNote.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed; if (n < 0) return;

        var area = draft.Areas[n]; var used = stage.Icons.Select(i => i.Group).Concat(_desk.Groups.Own.Select(g => g.Id)).Concat(draft.Areas.SelectMany(a => a.Groups)).ToHashSet();
        Keep(WhatPanel, () =>
        {
            WhatPanel.Children.Add(Chip(Text.EverythingElse, area.Groups.Count == 0, () => Canvas.Replace(area with { Groups = [] })));
            foreach (var g in _desk.Groups.All().Where(used.Contains))
                WhatPanel.Children.Add(Chip(_desk.NameOf(g), area.Groups.Contains(g), () => Canvas.Replace(area with { Groups = area.Groups.Contains(g) ? area.Groups.Where(x => x != g).ToList() : [.. area.Groups, g] })));
        });
        Keep(FillPanel, () => { foreach (var f in Enum.GetValues<Fill>()) FillPanel.Children.Add(Chip(Text.FillName(f), area.Fill == f, () => Canvas.Replace(area with { Fill = f }))); });
        var (_, _, w, h) = area.Cells(stage.Grids[area.Screen]); AreaNote.Text = Text.AreaStatus(each[n], w * h);
    }

    ToggleButton Chip(string name, bool on, Action click)
    {
        var c = new ToggleButton { Style = (Style)FindResource("Chip"), Content = name, IsChecked = on }; c.Click += (_, _) => { c.IsChecked = on; click(); }; return c;
    }

    void OnRemoveArea(object s, RoutedEventArgs e) { Canvas.Remove(); Canvas.Focus(); }
    void OnSaveLayout(object s, RoutedEventArgs e) { var p = Draft(); _desk.Own.Save(p); if (p.Screens != _screens) { _screens = p.Screens; BuildTabs(); } Open(new(null, p)); }
    void OnCancelLayout(object s, RoutedEventArgs e) => LeaveMaker();

    void LeaveMaker()
    {
        var draft = Draft(); var from = _editing; var same = from is null ? draft.Areas.Count == 0 : from.Name == draft.Name && from.Areas.SequenceEqual(draft.Areas); ShowPicker();
        if (!same) Say(Text.NotSaved, Text.KeepEditing, () => OpenMaker(from, draft));
    }

    void OnDeleteLayout(object s, RoutedEventArgs e)
    {
        if (_editing is not { } p) return; _desk.Own.Delete(p.Id); ShowPicker();
        Say(Text.Deleted(p.Name), Text.Undo, () => { _desk.Own.Save(p); Hide(Notice); if (Picker.IsVisible) BuildLayouts(); });
    }
}
