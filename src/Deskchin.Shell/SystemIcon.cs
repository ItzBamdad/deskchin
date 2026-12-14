using Deskchin.Render;
using Microsoft.Win32;
namespace Deskchin.Shell;

/// <summary>
/// Recycle Bin, This PC and the like. Their icons live in the same per-user registry values
/// that Windows' own "Desktop icon settings" window writes.
/// </summary>
static class SystemIcon
{
    internal static string Root = @"Software\Microsoft\Windows\CurrentVersion\Explorer\CLSID\"; const string Bin = "{645FF040-5081-101B-9F08-00AA002F954E}";
    static readonly string[] Known = [Bin, "{20D04FE0-3AEA-1069-A2D8-08002B30309D}", "{59031A47-3F72-44A7-89C5-5595FE6B30EE}", "{F02C1A0D-BE21-4350-88B0-7367FC96EF3C}", "{5399E694-6CE5-4D6C-8FCE-1D8870FDCBA0}"];

    public static string? Id(string path) => Known.FirstOrDefault(id => path.Equals("::" + id, StringComparison.OrdinalIgnoreCase));
    static string Key(string id, string name) => Root + id + @"\DefaultIcon|" + name;

    /// <summary>Every value we may overwrite. A null means the value was not there.</summary>
    public static Dictionary<string, string?> Read(string id) => (id == Bin ? new[] { "empty", "full", "" } : [""]).ToDictionary(n => Key(id, n), n => Get(Key(id, n)));

    /// <param name="write">Given a state ("empty", "full" or ""), where its icon comes from and its artwork, saves an icon and returns its location.</param>
    public static void Change(string id, Dictionary<string, string?> original, Picture art, Func<string, string?, Picture, string> write)
    {
        if (id != Bin) { Set(Key(id, ""), write("", original[Key(id, "")], art)); Refresh(); return; }
        // The bin's default value is always a copy of "full" or "empty", whichever is showing now.
        var now = Get(Key(id, "")); var isFull = now is not null && (now == Get(Key(id, "full")) || now == original[Key(id, "full")]);
        foreach (var (state, fallback) in new[] { ("empty", -55), ("full", -54) })
        {
            var location = original[Key(id, state)] ?? $@"%SystemRoot%\System32\imageres.dll,{fallback}";
            var icon = write(state, location, DesktopView.Extract(location) ?? art); Set(Key(id, state), icon);
            if (state == "full" == isFull) Set(Key(id, ""), icon);
        }
        Refresh();
    }

    public static void Restore(Dictionary<string, string?> original)
    {
        var shown = original.Keys.First(k => k.EndsWith('|')); var value = original[shown];
        if (original.Count > 1 && value is not null)      // the bin may have been filled or emptied since, so follow what it shows now
            value = original[shown + (Get(shown) == Get(shown + "empty") ? "empty" : "full")] ?? value;
        foreach (var (key, data) in original) if (key != shown) Set(key, data);
        Set(shown, value); Refresh();
    }

    public static void Refresh() => Native.SHChangeNotify(0x08000000, 0, null, IntPtr.Zero);      // SHCNE_ASSOCCHANGED, the only event that reloads system icons

    static string? Get(string key)
    {
        var p = key.Split('|'); using var k = Registry.CurrentUser.OpenSubKey(p[0]); return k?.GetValue(p[1], null, RegistryValueOptions.DoNotExpandEnvironmentNames) as string;
    }

    public static void Set(string key, string? data)
    {
        var p = key.Split('|'); using var k = Registry.CurrentUser.CreateSubKey(p[0]);
        if (data is null) k.DeleteValue(p[1], false); else k.SetValue(p[1], data, data.Contains('%') ? RegistryValueKind.ExpandString : RegistryValueKind.String);
    }
}
