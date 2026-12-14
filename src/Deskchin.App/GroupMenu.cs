using System.Windows.Controls;
using Deskchin.Core;
using Deskchin.Shared;
namespace Deskchin.App;

/// <summary>The list of groups an icon can be moved to, the same wherever it opens.</summary>
static class GroupMenu
{
    public static void Fill(ContextMenu menu, Desk desk, DesktopIcon icon, Action<string?> choose)
    {
        foreach (var id in desk.Groups.All()) Add(desk.NameOf(id), id == icon.Group, id);
        if (!desk.Groups.Icons.ContainsKey(icon.Id)) return;
        menu.Items.Add(new Separator()); Add(Text.Automatic, false, null);

        void Add(string name, bool current, string? id) { var m = new MenuItem { Header = new TextBlock { Text = name }, IsChecked = current }; System.Windows.Automation.AutomationProperties.SetName(m, name); m.Click += (_, _) => choose(id); menu.Items.Add(m); }
    }
}
