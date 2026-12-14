namespace Deskchin.Core;

/// <summary>A group the user made, such as "Engineering" or "University".</summary>
public sealed record OwnGroup(string Id, string Name);

/// <summary>
/// The user's say in what belongs together. An icon they moved by hand wins, then a rule for its file type,
/// then what Deskchin recognised.
/// </summary>
public sealed class Grouping
{
    public List<OwnGroup> Own { get; set; } = [];
    /// <summary>Icon id to group.</summary>
    public Dictionary<string, string> Icons { get; set; } = [];
    /// <summary>File type such as ".pdf" to group.</summary>
    public Dictionary<string, string> Types { get; set; } = [];
    /// <summary>The user's order. Groups missing from it keep their usual place after the listed ones.</summary>
    public List<string> Order { get; set; } = [];

    static readonly string[] Recognised = Enum.GetNames<Category>();

    /// <summary>Every group there is, in the order layouts use them.</summary>
    public IReadOnlyList<string> All()
    {
        var known = Own.Select(g => g.Id).Concat(Recognised).ToList();                            // the user's own groups come first until they say otherwise
        return Order.Where(known.Contains).Concat(known).Distinct().ToList();
    }

    public IReadOnlyList<DesktopIcon> Apply(IEnumerable<DesktopIcon> icons)
    {
        var rank = All().Select((id, i) => (id, i)).ToDictionary(x => x.id, x => x.i); return icons.Select(One).ToList();
        DesktopIcon One(DesktopIcon i)
        {
            var type = Classifier.FileType(i); var group = Icons.GetValueOrDefault(i.Id) ?? (type is null ? null : Types.GetValueOrDefault(type));
            if (group is null || !rank.ContainsKey(group)) group = i.Category.ToString();
            return i with { Category = Enum.TryParse<Category>(group, out var c) ? c : i.Category, Group = group, Rank = rank[group] };
        }
    }

    public OwnGroup Add(string name) { var g = new OwnGroup("own-" + Guid.NewGuid().ToString("N")[..8], name.Trim()); Own.Add(g); Order = [g.Id, .. All().Where(id => id != g.Id)]; return g; }
    public void Rename(string id, string name) { var i = Own.FindIndex(g => g.Id == id); if (i >= 0 && name.Trim() is { Length: > 0 } n) Own[i] = new(id, n); }

    /// <summary>Its icons go back to the groups Deskchin recognised.</summary>
    public void Remove(string id)
    {
        Own.RemoveAll(g => g.Id == id); Order.Remove(id);
        foreach (var k in Icons.Where(p => p.Value == id).Select(p => p.Key).ToList()) Icons.Remove(k);
        foreach (var k in Types.Where(p => p.Value == id).Select(p => p.Key).ToList()) Types.Remove(k);
    }

    /// <summary>Puts a group directly before or after another one.</summary>
    public void Place(string id, string neighbour, bool after)
    {
        if (id == neighbour) return; var all = All().ToList(); if (!all.Remove(id)) return; var at = all.IndexOf(neighbour); if (at < 0) return;
        all.Insert(after ? at + 1 : at, id); Order = all;
    }
}
