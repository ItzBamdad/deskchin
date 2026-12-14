using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Deskchin.Core;
using Deskchin.Render;
using Deskchin.Shared;
namespace Deskchin.Shell;

/// <summary>One icon Deskchin has changed, with what it was before. Values holds registry entries for system icons.</summary>
public sealed record Changed(string Path, string Original, string IconFile)
{
    public Dictionary<string, string?>? Values { get; init; }
}

/// <summary>
/// Swaps desktop icons for rendered ones and puts them back. The original of every icon is on disk before that icon is touched.
/// Shortcuts on the shared Public desktop need admin once, through a helper that can do nothing but set their icon.
/// </summary>
public sealed class IconChanger
{
    readonly string _folder, _shared, _list;
    readonly Dictionary<string, Changed> _changed;
    public static string PublicDesktop { get; } = Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory);

    /// <param name="sharedFolder">Icons for shared shortcuts live here, so other accounts on this PC can see them too.</param>
    public IconChanger(string dataFolder, string? sharedFolder = null)
    {
        _folder = Path.Combine(dataFolder, "icons"); _list = Path.Combine(dataFolder, "changed-icons.json");
        _shared = sharedFolder ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Deskchin", Key(Environment.UserDomainName + "\\" + Environment.UserName));
        _changed = File.Exists(_list) ? JsonSerializer.Deserialize<Dictionary<string, Changed>>(File.ReadAllText(_list)) ?? [] : [];
    }

    public bool Any => _changed.Count > 0;
    public int Count => _changed.Count;
    public bool IsChanged(string path) => _changed.ContainsKey(path);

    /// <summary>Ordinary files and folders are left alone: Windows sets a file's icon by its type, not one by one.</summary>
    public static bool CanChange(DesktopIcon icon) => icon.Kind == IconKind.Shortcut && File.Exists(icon.Path) || icon.Kind == IconKind.System && SystemIcon.Id(icon.Path) is not null;

    /// <summary>True when changing this icon would bring up the Windows admin question. Once it points at our file, redrawing it does not.</summary>
    public bool NeedsAdmin(DesktopIcon icon) => IsProtected(icon.Path) && !_changed.ContainsKey(icon.Path);
    static bool IsProtected(string path) => string.Equals(Path.GetDirectoryName(path), PublicDesktop, StringComparison.OrdinalIgnoreCase) && !CanWrite(path);
    static bool CanWrite(string path)
    {
        try { using var _ = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite | FileShare.Delete); return true; }
        catch (Exception e) when (e is UnauthorizedAccessException or IOException) { return false; }
    }

    static string Key(string s) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(s.ToLowerInvariant())))[..16].ToLowerInvariant();
    string ArtFile(string path) => Path.Combine(_folder, "original-" + Key(path) + ".bin");

    /// <summary>The icon's own artwork, even while a rendered one is in its place.</summary>
    public Picture? Original(string path)
    {
        if (!_changed.TryGetValue(path, out var c) || !File.Exists(ArtFile(path)) || c.Values is null && !IsOurs(c)) return DesktopView.Artwork(path);
        return Kept(path)[0];
    }

    /// <summary>The kept artwork: the big picture first, then the sizes the rest of Windows uses.</summary>
    List<Picture> Kept(string path)
    {
        var b = File.ReadAllBytes(ArtFile(path)); var all = new List<Picture>();
        for (var at = 0; at + 8 <= b.Length;) { int w = BitConverter.ToInt32(b, at), h = BitConverter.ToInt32(b, at + 4), end = at + 8 + w * h * 4; all.Add(new(w, h, b[(at + 8)..end])); at = end; }
        return all;
    }

    void KeepArt(string path, Picture big, IEnumerable<Picture?> others)
    {
        Directory.CreateDirectory(_folder); using var f = new BinaryWriter(File.Create(ArtFile(path)));
        foreach (var p in others.OfType<Picture>().Prepend(big)) { f.Write(p.Width); f.Write(p.Height); f.Write(p.Bgra); }
    }

    /// <summary>One .ico: the new look at the desktop's size, the original artwork at every other size.</summary>
    static byte[] Mix(IconSizes sizes, Func<int, Picture> redraw, Picture big, IReadOnlyList<Picture> originals) =>
        IcoFile.Write(sizes.Redrawn.Select(redraw).Concat(sizes.Original.Select(n => originals.FirstOrDefault(p => p.Width == n && p.Height == n) ?? big.Resize(n, n))).OrderBy(p => p.Width));

    void Remember(Changed c) { _changed[c.Path] = c; Save(); }
    void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_list)!);
        File.WriteAllText(_list + ".tmp", JsonSerializer.Serialize(_changed, new JsonSerializerOptions { WriteIndented = true })); File.Move(_list + ".tmp", _list, true);
    }

    /// <summary>False when the shortcut is gone, or something else gave it another icon after we did.</summary>
    static bool IsOurs(Changed c) => File.Exists(c.Path) && string.Equals(Shortcut.Split(Shortcut.Icon(c.Path)).File, c.IconFile, StringComparison.OrdinalIgnoreCase);

    /// <param name="draw">Given an icon and its original artwork, returns what draws it in the new look at any size.</param>
    /// <param name="askAdmin">Runs the elevated helper with a job file; returns false when the user says no.</param>
    public ChangeResult Apply(IReadOnlyList<DesktopIcon> icons, IconSizes sizes, Func<DesktopIcon, Picture, Func<int, Picture>> draw, Func<string, bool> askAdmin)
    {
        int done = 0, skipped = 0; var forAdmin = new List<Job>();
        foreach (var icon in icons.OrderBy(i => SystemIcon.Id(i.Path) is not null))          // Windows' own icons last: each makes Explorer reload the desktop, and it must not do that halfway through the rest
        {
            try
            {
                if (!CanChange(icon) || Original(icon.Path) is not { } art) { skipped++; continue; }
                if (SystemIcon.Id(icon.Path) is { } id) { ApplySystem(icon, id, art, sizes, draw); done++; continue; }

                _changed.TryGetValue(icon.Path, out var before); var ours = before is not null && IsOurs(before); var isProtected = IsProtected(icon.Path);
                var folder = isProtected ? _shared : _folder; Directory.CreateDirectory(folder);
                // Your own shortcuts get a new file name each time, so Explorer cannot show a stale picture. Shared ones keep theirs, so they ask for admin only once.
                var file = isProtected ? Path.Combine(folder, Key(icon.Path) + ".ico") : Path.Combine(folder, $"{Key(icon.Path)}-{DateTime.UtcNow.Ticks:x}.ico");
                var original = ours ? before!.Original : Shortcut.Icon(icon.Path);
                if (!ours) { KeepArt(icon.Path, art, sizes.Original.Select(n => DesktopView.Artwork(icon.Path, n))); Remember(new(icon.Path, original, file)); }
                File.WriteAllBytes(file, Mix(Shortcut.IsUrl(icon.Path) ? sizes.Everywhere : sizes, draw(icon, art), art, Kept(icon.Path)));

                if (!isProtected) { Shortcut.SetIcon(icon.Path, file + ",0"); Remember(new(icon.Path, original, file)); if (before is not null && before.IconFile != file) Delete(before.IconFile); done++; }
                else if (ours) { Native.SHUpdateImageW(file, 0, 0, Native.Shell_GetCachedImageIndexW(file, 0, 0)); Shortcut.Refresh(icon.Path); done++; }
                else forAdmin.Add(new(icon.Path, file + ",0"));
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or COMException) { skipped++; if (_changed.TryGetValue(icon.Path, out var c) && c.Values is null && !Try(() => IsOurs(c))) Forget(icon.Path); }
        }
        var refused = RunAsAdmin(forAdmin, askAdmin); foreach (var j in refused) Forget(j.Path);
        return new(done + forAdmin.Count - refused.Count, refused.Count, skipped);
    }

    public ChangeResult Restore(Func<string, bool> askAdmin)
    {
        int done = 0, skipped = 0; var forAdmin = new List<Job>();
        foreach (var c in _changed.Values.OrderBy(c => c.Values is not null).ToList())
        {
            try
            {
                if (c.Values is not null) { SystemIcon.Restore(c.Values); Forget(c.Path); done++; }
                else if (!IsOurs(c)) { Forget(c.Path); done++; }
                else if (IsProtected(c.Path)) forAdmin.Add(new(c.Path, c.Original));
                else { Shortcut.SetIcon(c.Path, c.Original); Forget(c.Path); done++; }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or COMException) { skipped++; }
        }
        var refused = RunAsAdmin(forAdmin, askAdmin); foreach (var j in forAdmin.Except(refused)) Forget(j.Path);
        return new(done + forAdmin.Count - refused.Count, refused.Count, skipped);
    }

    void Forget(string path)
    {
        if (!_changed.Remove(path, out var c)) return;
        Save(); Delete(c.IconFile); Delete(ArtFile(path));
        if (Directory.Exists(_folder)) foreach (var f in Directory.GetFiles(_folder, Key(path) + "-*.ico")) Delete(f);
    }
    static void Delete(string file) { if (file.Length > 0) Try(() => { File.Delete(file); return true; }); }
    static bool Try(Func<bool> act) { try { return act(); } catch (Exception e) when (e is IOException or UnauthorizedAccessException or COMException) { return false; } }

    void ApplySystem(DesktopIcon icon, string id, Picture art, IconSizes sizes, Func<DesktopIcon, Picture, Func<int, Picture>> draw)
    {
        Directory.CreateDirectory(_folder); _changed.TryGetValue(icon.Path, out var before);
        var original = before?.Values ?? SystemIcon.Read(id); if (before is null) { KeepArt(icon.Path, art, []); Remember(new(icon.Path, "", "") { Values = original }); }
        var old = Directory.GetFiles(_folder, Key(icon.Path) + "-*.ico"); var stamp = DateTime.UtcNow.Ticks.ToString("x");
        SystemIcon.Change(id, original, art, (state, location, picture) =>
        {
            var file = Path.Combine(_folder, $"{Key(icon.Path)}-{stamp}{state}.ico"); File.WriteAllBytes(file, Mix(sizes, draw(icon, picture), picture, location is null ? [] : sizes.Original.Select(n => DesktopView.Extract(location, n)).OfType<Picture>().ToList())); return file + ",0";
        });
        foreach (var f in old) Delete(f);
    }

    // ---- admin helper ----
    internal sealed record Job(string Path, string Icon);

    List<Job> RunAsAdmin(List<Job> jobs, Func<string, bool> ask)
    {
        if (jobs.Count == 0) return [];
        Directory.CreateDirectory(_folder); var file = Path.Combine(_folder, "admin-job.json"); File.WriteAllText(file, JsonSerializer.Serialize(jobs));
        try { ask(file); } finally { Delete(file); }
        var refused = jobs.Where(j => !Try(() => string.Equals(Shortcut.Icon(j.Path), j.Icon, StringComparison.OrdinalIgnoreCase))).ToList();       // trust the files, not the helper's word
        foreach (var j in jobs.Except(refused)) { Shortcut.Announce(j.Path, j.Icon); Shortcut.Refresh(j.Path); }
        return refused;
    }

    /// <summary>Starts this program again with admin rights to run one job file. False when the user declines.</summary>
    public static bool AskWindows(string jobFile)
    {
        try
        {
            using var p = Process.Start(new ProcessStartInfo(Environment.ProcessPath!, ["--set-public-icons", jobFile]) { UseShellExecute = true, Verb = "runas" });
            p!.WaitForExit(); return p.ExitCode == 0;
        }
        catch (System.ComponentModel.Win32Exception) { return false; }
    }

    /// <summary>Runs with admin rights, so it trusts nothing in the job: only shortcuts directly on the Public desktop, and only their icon.</summary>
    public static int RunJob(string jobFile) => RunJob(jobFile, PublicDesktop);
    internal static int RunJob(string jobFile, string desktop)
    {
        var failed = 0;
        foreach (var job in JsonSerializer.Deserialize<List<Job>>(File.ReadAllText(jobFile)) ?? [])
            if (!Try(() =>
            {
                var full = Path.GetFullPath(job.Path); var isShortcut = Path.GetExtension(full).ToLowerInvariant() is ".lnk" or ".url";
                if (!isShortcut || !string.Equals(Path.GetDirectoryName(full), desktop, StringComparison.OrdinalIgnoreCase)) return false;
                if (!File.Exists(full) || (File.GetAttributes(full) & FileAttributes.ReparsePoint) != 0) return false;
                Shortcut.SetIcon(full, job.Icon); return true;
            })) failed++;
        return failed == 0 ? 0 : 1;
    }
}
