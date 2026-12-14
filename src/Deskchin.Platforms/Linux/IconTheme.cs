namespace Deskchin.Platforms.Linux;

/// <summary>Finds the picture file for an icon name, the way the freedesktop icon theme rules say.</summary>
sealed class IconTheme
{
    sealed record Folder(string Path, int Size, int Scale, string Type, int Min, int Max, int Threshold);
    readonly List<(string Name, List<Folder> Folders)> _themes = []; readonly IReadOnlyList<string> _roots; readonly Dictionary<(string, int), string?> _found = [];

    public IconTheme(string name, IReadOnlyList<string>? roots = null) { _roots = roots ?? Roots(); Load(name); Load("hicolor"); }

    static List<string> Roots()
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile); var data = Environment.GetEnvironmentVariable("XDG_DATA_DIRS") is { Length: > 0 } d ? d : "/usr/local/share:/usr/share";
        return new[] { Path.Combine(home, ".icons"), Path.Combine(Environment.GetEnvironmentVariable("XDG_DATA_HOME") is { Length: > 0 } h ? h : Path.Combine(home, ".local/share"), "icons") }
            .Concat(data.Split(':', StringSplitOptions.RemoveEmptyEntries).Select(x => Path.Combine(x, "icons")))
            .Concat([Path.Combine(home, ".local/share/flatpak/exports/share/icons"), "/var/lib/flatpak/exports/share/icons", "/usr/share/icons"]).Distinct().Where(Directory.Exists).ToList();
    }

    void Load(string name)
    {
        if (_themes.Any(t => t.Name == name) || _themes.Count > 12) return;
        var index = _roots.Select(r => KeyFile.Open(Path.Combine(r, name, "index.theme"))).FirstOrDefault(k => k is not null); if (index is null) return;
        int Number(string group, string key, int otherwise) => int.TryParse(index.Get(group, key), out var n) ? n : otherwise;
        var folders = ((index.Get("Icon Theme", "Directories") ?? "") + "," + (index.Get("Icon Theme", "ScaledDirectories") ?? "")).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(f =>
        {
            var size = Number(f, "Size", 48); return new Folder(f, size, Number(f, "Scale", 1), index.Get(f, "Type") ?? "Threshold", Number(f, "MinSize", size), Number(f, "MaxSize", size), Number(f, "Threshold", 2));
        }).ToList();
        _themes.Add((name, folders));
        foreach (var parent in (index.Get("Icon Theme", "Inherits") ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)) Load(parent);
    }

    /// <param name="icon">A name such as "firefox", or the full path of a picture.</param>
    public string? Find(string icon, int size)
    {
        if (icon.Length == 0) return null; if (icon.StartsWith("file://", StringComparison.Ordinal) && Uri.TryCreate(icon, UriKind.Absolute, out var uri)) icon = uri.LocalPath;
        if (icon[0] == '/') return File.Exists(icon) ? icon : null;
        if (Path.GetExtension(icon).ToLowerInvariant() is ".png" or ".svg" or ".xpm") icon = icon[..^4];
        if (_found.TryGetValue((icon, size), out var known)) return known;
        return _found[(icon, size)] = Search(icon, size);
    }

    string? Search(string icon, int size)
    {
        foreach (var (theme, folders) in _themes)
        {
            // Drawings fit any size, then the closest picture that is not too small.
            foreach (var f in folders.OrderBy(f => Distance(f, size)))
                foreach (var root in _roots)
                    foreach (var type in new[] { ".svg", ".png" })
                        if (Path.Combine(root, theme, f.Path, icon + type) is var path && File.Exists(path)) return path;
        }
        foreach (var folder in _roots.Append("/usr/share/pixmaps")) foreach (var type in new[] { ".svg", ".png" }) if (Path.Combine(folder, icon + type) is var path && File.Exists(path)) return path;
        return null;
    }

    static int Distance(Folder f, int size)
    {
        if (f.Path.Contains("symbolic", StringComparison.Ordinal)) return 100000;
        int low = (f.Type == "Scalable" ? f.Min : f.Size) * f.Scale, high = (f.Type == "Scalable" ? f.Max : f.Size) * f.Scale;
        return size > high ? (size - high) * 3 : size < low ? low - size : 0;
    }
}
