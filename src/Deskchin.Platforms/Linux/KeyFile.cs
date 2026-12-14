namespace Deskchin.Platforms.Linux;

/// <summary>Reads the [group] key=value files Linux desktops use for launchers, icon themes and settings.</summary>
sealed class KeyFile
{
    readonly Dictionary<string, Dictionary<string, string>> _groups = new(StringComparer.Ordinal);

    public KeyFile(string text)
    {
        Dictionary<string, string>? group = null;
        foreach (var raw in text.Split('\n'))
        {
            var line = raw.TrimEnd('\r'); if (line.Length == 0 || line[0] == '#') continue;
            if (line[0] == '[') { var end = line.LastIndexOf(']'); if (end < 1) continue; var name = line[1..end]; if (!_groups.TryGetValue(name, out group)) _groups[name] = group = new(StringComparer.Ordinal); continue; }
            var at = line.IndexOf('='); if (at > 0 && group is not null) group.TryAdd(line[..at].Trim(), line[(at + 1)..].Trim());
        }
    }

    public static KeyFile? Open(string path) { try { return File.Exists(path) ? new(File.ReadAllText(path)) : null; } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return null; } }

    public string? Get(string group, string key) => _groups.TryGetValue(group, out var g) && g.TryGetValue(key, out var v) ? v : null;
    public IReadOnlyCollection<string> Groups => _groups.Keys;

    /// <summary>The value in the user's language, such as Name[fa], or the plain one.</summary>
    public string? Local(string group, string key)
    {
        var lang = (Environment.GetEnvironmentVariable("LC_ALL") is { Length: > 0 } a ? a : Environment.GetEnvironmentVariable("LC_MESSAGES") is { Length: > 0 } m ? m : Environment.GetEnvironmentVariable("LANG") ?? "").Split('.', '@')[0];
        return (lang.Length > 0 ? Get(group, $"{key}[{lang}]") ?? Get(group, $"{key}[{lang.Split('_')[0]}]") : null) ?? Get(group, key);
    }

    /// <summary>Changes one key and leaves every other byte of the text alone. Null removes the line.</summary>
    public static string With(string text, string group, string key, string? value)
    {
        var newline = text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n"; var lines = text.Split('\n').ToList(); int start = lines.FindIndex(l => l.Trim() == $"[{group}]"); if (start < 0) return text;
        for (var i = start + 1; i < lines.Count && !lines[i].StartsWith('['); i++)
        {
            var at = lines[i].IndexOf('='); if (at < 1 || lines[i][..at].Trim() != key) continue;
            if (value is null) lines.RemoveAt(i); else lines[i] = key + "=" + value + (newline.Length == 2 ? "\r" : ""); return string.Join('\n', lines);
        }
        if (value is not null) lines.Insert(start + 1, key + "=" + value + (newline.Length == 2 ? "\r" : "")); return string.Join('\n', lines);
    }
}
