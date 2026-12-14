using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Media;
using Deskchin.Core;
using Deskchin.Shared;
namespace Deskchin.Ui;

/// <summary>The list of groups an icon can be moved to, the same wherever it opens.</summary>
static class GroupMenu
{
    public static void Fill(ContextMenu menu, Desk desk, DesktopIcon icon, Action<string?> choose)
    {
        foreach (var id in desk.Groups.All()) Add(menu, desk.NameOf(id), id == icon.Group, () => choose(id));
        if (!desk.Groups.Icons.ContainsKey(icon.Id)) return;
        menu.Items.Add(new Separator()); Add(menu, Text.Automatic, false, () => choose(null));
    }

    public static void Add(ContextMenu menu, string name, bool current, Action act)
    {
        var m = new MenuItem { Header = new TextBlock { Text = name }, Icon = current ? new Avalonia.Controls.Shapes.Path { Data = Geometry.Parse("M0,4 L3.5,7.5 L10,0"), Stroke = Look.Brush("Ink"), StrokeThickness = 1.8, FlowDirection = FlowDirection.LeftToRight } : null };
        AutomationProperties.SetName(m, name); m.Click += (_, _) => act(); menu.Items.Add(m);
    }
}
