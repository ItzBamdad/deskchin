using System.Security.Cryptography;
using System.Text;
using Deskchin.Core;
using Deskchin.Render;
namespace Deskchin.Platforms.Linux;

/// <summary>What is in the Desktop folder, and what each thing looks like.</summary>
sealed class DesktopFolder(string path, Func<string> themeName)
{
    const string Entry = "Desktop Entry";
    (string Name, IconTheme Theme)? _theme;
    IconTheme Theme { get { var name = themeName(); if (_theme is not { } t || t.Name != name) _theme = t = (name, new IconTheme(name)); return t.Theme; } }
    public string Path => path;
    public static string Default => Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory, Environment.SpecialFolderOption.DoNotVerify);

    /// <summary>The icons, without positions.</summary>
    public List<DesktopIcon> Read()
    {
        if (!Directory.Exists(path)) return [];
        var hidden = File.Exists(System.IO.Path.Combine(path, ".hidden")) ? File.ReadAllLines(System.IO.Path.Combine(path, ".hidden")).ToHashSet() : [];
        return Directory.EnumerateFileSystemEntries(path).Select(p => (Path: p, Name: System.IO.Path.GetFileName(p))).Where(x => !x.Name.StartsWith('.') && !x.Name.EndsWith('~') && !hidden.Contains(x.Name)).OrderBy(x => x.Name, StringComparer.Ordinal).Select(x => One(x.Path, x.Name)).ToList();
    }

    static DesktopIcon One(string p, string name)
    {
        if (name.EndsWith(".desktop", StringComparison.Ordinal) && KeyFile.Open(p) is { } k && k.Groups.Contains(Entry))
        {
            var shown = k.Local(Entry, "Name") is { Length: > 0 } n ? n : name[..^8]; var link = k.Get(Entry, "URL") ?? "";
            if (link.StartsWith("trash:", StringComparison.Ordinal) || k.Get(Entry, "EmptyIcon") is not null || k.Get(Entry, "Type") == "FSDevice") return new(p, shown, p, IconKind.System, 0, 0);
            return new(p, shown, p, IconKind.Shortcut, 0, 0, link.Length > 0 ? link : Program(k.Get(Entry, "Exec") ?? ""));
        }
        if (Directory.Exists(p)) return new(p, name, p, IconKind.Folder, 0, 0);
        return new(p, name, p, IconKind.File, 0, 0);
    }

    /// <summary>The program a launcher starts, past wrappers such as "env X=1" and "flatpak run".</summary>
    internal static string Program(string exec)
    {
        var words = new List<string>(); var word = new StringBuilder(); var quoted = false;
        foreach (var c in exec) { if (c == '"') quoted = !quoted; else if (c == ' ' && !quoted) { if (word.Length > 0) words.Add(word.ToString()); word.Clear(); } else word.Append(c); }
        if (word.Length > 0) words.Add(word.ToString());
        var at = 0; while (at < words.Count && (words[at] is "env" or "sh" or "bash" or "-c" || words[at].EndsWith("/env", StringComparison.Ordinal) || words[at].Contains('=') && !words[at].StartsWith('/') && !words[at].StartsWith('-'))) at++;
        if (at >= words.Count) return "";
        if (System.IO.Path.GetFileName(words[at]) == "flatpak") return words.Skip(at + 1).FirstOrDefault(w => !w.StartsWith('-') && w.Contains('.')) is { } app ? app[(app.LastIndexOf('.') + 1)..] : "";
        if (System.IO.Path.GetFileName(words[at]) == "snap" && at + 2 < words.Count) return words[at + 2];
        if (System.IO.Path.GetFileName(words[at]) == "steam" && words.FirstOrDefault(w => w.StartsWith("steam://", StringComparison.Ordinal)) is { } game) return game;
        return words[at];
    }

    public string? IconOf(string file) => KeyFile.Open(file)?.Get(Entry, "Icon");

    /// <param name="custom">A picture the desktop was told to use for this file, if any.</param>
    public Picture? Artwork(string file, int size, string? custom = null)
    {
        if (custom is { Length: > 0 } && Theme.Find(custom, size) is { } own && Images.Square(own, size) is { } set) return set;
        if (file.EndsWith(".desktop", StringComparison.Ordinal) && IconOf(file) is { Length: > 0 } icon && Theme.Find(icon, size) is { } found && Images.Square(found, size) is { } p) return p;
        if (Preview(file, size) is { } preview) return preview;
        foreach (var name in Names(file)) if (Theme.Find(name, size) is { } f && Images.Square(f, size) is { } art) return art;
        return null;
    }

    static IEnumerable<string> Names(string file)
    {
        foreach (var n in Gio.IconNames(file)) yield return n;
        if (Directory.Exists(file)) { yield return "folder"; yield return "inode-directory"; }
        if (file.EndsWith(".desktop", StringComparison.Ordinal)) yield return "application-x-executable";
        var kind = Classifier.Classify(new(file, file, file, IconKind.File, 0, 0)) switch { Category.Pictures => "image-x-generic", Category.Recordings => "video-x-generic", Category.Archives => "package-x-generic", Category.Documents => "x-office-document", _ => "text-x-generic" };
        yield return kind; yield return "text-x-generic"; yield return "unknown";
    }

    /// <summary>Pictures show themselves. Films and documents show the thumbnail the file manager made, when there is one.</summary>
    static Picture? Preview(string file, int size)
    {
        var info = new FileInfo(file); if (!info.Exists) return null;
        if (System.IO.Path.GetExtension(file).ToLowerInvariant() is ".png" or ".jpg" or ".jpeg" or ".gif" or ".webp" or ".bmp" or ".svg" && info.Length < 30_000_000 && Images.Square(file, size) is { } own) return own;
        var cache = Environment.GetEnvironmentVariable("XDG_CACHE_HOME") is { Length: > 0 } c ? c : System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".cache");
        var name = Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes(new Uri(file).AbsoluteUri))).ToLowerInvariant() + ".png";
        return new[] { "x-large", "large", "normal" }.Select(s => System.IO.Path.Combine(cache, "thumbnails", s, name)).FirstOrDefault(File.Exists) is { } thumb ? Images.Square(thumb, size) : null;
    }
}
