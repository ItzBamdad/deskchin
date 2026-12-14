using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Deskchin.Core;
using Deskchin.Render;
using Deskchin.Shared;
namespace Deskchin.Platforms;

/// <summary>How one system stores the picture of one desktop icon. Only the copy on the desktop may ever change, never the app behind it.</summary>
interface IIconSlot
{
    bool CanChange(DesktopIcon icon);
    /// <summary>What the icon is set to now, exactly enough to set it again later.</summary>
    /// <param name="keep">True when this is about to be changed, so anything too big for the list must be saved now.</param>
    string Read(string path, bool keep);
    /// <summary>Points the icon at a PNG and returns what it is set to afterwards.</summary>
    string Set(string path, string png);
    /// <summary>Puts back what <see cref="Read"/> returned.</summary>
    void Write(string path, string was);
    /// <summary>The icon's picture as the desktop shows it now.</summary>
    Picture? Artwork(string path, int size);
    /// <summary>Called once after a batch, for desktops that need a nudge to look again.</summary>
    void Done();
}

/// <summary>One icon Deskchin has changed: what it was before, and what it was set to.</summary>
sealed record ChangedIcon(string Path, string Was, string Now, string Png);

/// <summary>Swaps desktop icons for rendered ones and puts them back, on systems where an icon is a setting of one file.</summary>
sealed class FileIconChanger : IIconChanger
{
    const int ArtSize = 256;
    static readonly JsonSerializerOptions Json = new() { WriteIndented = true };
    readonly string _folder, _list; readonly IIconSlot _slot; readonly Dictionary<string, ChangedIcon> _changed = [];

    public FileIconChanger(string dataFolder, IIconSlot slot)
    {
        _folder = Path.Combine(dataFolder, "icons"); _list = Path.Combine(dataFolder, "changed-icons.json"); _slot = slot;
        if (!File.Exists(_list)) return;
        try { _changed = JsonSerializer.Deserialize<Dictionary<string, ChangedIcon>>(File.ReadAllText(_list)) ?? []; } catch (JsonException) { File.Move(_list, _list + ".broken", true); }
    }

    public bool Any => _changed.Count > 0;
    public bool IsChanged(string path) => _changed.ContainsKey(path);
    public bool CanChange(DesktopIcon icon) => _slot.CanChange(icon);
    public bool NeedsAdmin(DesktopIcon icon) => false;
    public bool ShowsElsewhere(DesktopState state) => false;

    static string Key(string s) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(s)))[..16].ToLowerInvariant();
    string ArtFile(string path) => Path.Combine(_folder, "original-" + Key(path) + ".png");

    /// <summary>False when the icon is gone, or something else gave it another picture after we did.</summary>
    bool IsOurs(ChangedIcon c) => Try(() => Path.Exists(c.Path) && _slot.Read(c.Path, false) == c.Now);

    public Picture? Original(string path) => _changed.TryGetValue(path, out var c) && IsOurs(c) && Images.Load(ArtFile(path)) is { } kept ? kept : _slot.Artwork(path, ArtSize);

    public ChangeResult Apply(DesktopState state, Func<DesktopIcon, Picture, Func<int, Picture>> draw)
    {
        int done = 0, skipped = 0; Directory.CreateDirectory(_folder);
        // Drawn several times larger than shown, so it stays sharp on dense displays.
        var size = Math.Clamp((int)Math.Ceiling(state.IconSize * Math.Max(2, state.Scale)), 128, 512);
        foreach (var icon in state.Icons)
        {
            if (!CanChange(icon)) { skipped++; continue; }
            var ok = Try(() =>
            {
                if (Original(icon.Path) is not { } art) return false;
                _changed.TryGetValue(icon.Path, out var before); var ours = before is not null && IsOurs(before); var was = ours ? before!.Was : _slot.Read(icon.Path, true);
                // A new file name each time, so the desktop cannot show a picture it remembers.
                var png = Path.Combine(_folder, $"{Key(icon.Path)}-{DateTime.UtcNow.Ticks:x}.png"); Images.SavePng(draw(icon, art)(size), png);
                if (!ours) { Images.SavePng(art, ArtFile(icon.Path)); Remember(new(icon.Path, was, was, png)); }                     // on disk before the icon is touched
                Remember(new(icon.Path, was, _slot.Set(icon.Path, png), png)); if (before is not null && before.Png != png) Delete(before.Png); return true;
            });
            if (ok) done++; else { skipped++; if (_changed.TryGetValue(icon.Path, out var c) && c.Was == c.Now) Forget(icon.Path); }
        }
        _slot.Done(); return new(done, 0, skipped);
    }

    public ChangeResult Restore()
    {
        int done = 0, skipped = 0;
        foreach (var c in _changed.Values.ToList())
            if (!IsOurs(c) || Try(() => { _slot.Write(c.Path, c.Was); return true; })) { Forget(c.Path); done++; } else skipped++;
        _slot.Done(); return new(done, 0, skipped);
    }

    void Remember(ChangedIcon c) { _changed[c.Path] = c; Save(); }
    void Forget(string path) { if (!_changed.Remove(path, out var c)) return; Save(); Delete(c.Png); Delete(ArtFile(path)); }
    void Save() { File.WriteAllText(_list + ".tmp", JsonSerializer.Serialize(_changed, Json)); File.Move(_list + ".tmp", _list, true); }
    static void Delete(string file) => Try(() => { File.Delete(file); return true; });
    static bool Try(Func<bool> act) { try { return act(); } catch (Exception e) when (e is IOException or UnauthorizedAccessException or DesktopException) { return false; } }
}
