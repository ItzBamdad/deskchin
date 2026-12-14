using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
namespace Deskchin.Shell;

/// <summary>Reads and changes the icon of .lnk and .url files. Nothing else in them is touched.</summary>
static class Shortcut
{
    public static bool IsUrl(string path) => path.EndsWith(".url", StringComparison.OrdinalIgnoreCase);
    static IShellLinkW New() => (IShellLinkW)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("00021401-0000-0000-C000-000000000046"))!)!;
    static IShellLinkW Open(string path, uint mode) { var link = New(); Native.Check(((IPersistFile)link).Load(path, mode)); return link; }

    public static string? Target(string path)
    {
        try
        {
            if (IsUrl(path)) return Ini(path, "URL");
            var s = new StringBuilder(4096); return Open(path, 0).GetPath(s, s.Capacity, IntPtr.Zero, 0) >= 0 ? s.ToString() : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or COMException) { return null; }
    }

    /// <summary>The icon setting as written in the file, such as "C:\App\app.exe,0". Empty means the target's own icon.</summary>
    public static string Icon(string path)
    {
        if (IsUrl(path))
        {
            var file = Ini(path, "IconFile"); if (file.Length == 0) return "";
            return $"{file},{(int.TryParse(Ini(path, "IconIndex"), out var n) ? n : 0)}";
        }
        var s = new StringBuilder(4096); Native.Check(Open(path, 0).GetIconLocation(s, s.Capacity, out var index));
        return s.Length == 0 ? "" : $"{s},{index}";
    }

    public static void SetIcon(string path, string location)
    {
        var (file, index) = location.Length == 0 ? ("", 0) : Split(location);
        if (IsUrl(path))
        {
            Write(path, "IconFile", file.Length == 0 ? null : file); Write(path, "IconIndex", file.Length == 0 ? null : index.ToString()); Announce(path, location);
        }
        else
        {
            var link = Open(path, 2); Native.Check(link.SetIconLocation(file, index)); Native.Check(((IPersistFile)link).Save(null, true));
        }
        Refresh(path);
    }

    /// <summary>
    /// Every program remembers where a .url file's icon is until that same program saves the file through Windows' own object.
    /// So this saves it once here and once inside Explorer, then puts the exact contents back, because Windows reorders the lines.
    /// </summary>
    public static bool Announce(string path, string location)
    {
        if (!IsUrl(path)) return true; var heard = false;
        byte[] wanted;
        // Going back to no icon of its own only counts after another one was saved.
        (string File, int Index)[] steps = location.Length == 0 ? [(Path.Combine(Environment.SystemDirectory, "shell32.dll"), 0), ("", 0)] : [Split(location)];
        try { wanted = File.ReadAllBytes(path); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return false; }
        Quietly(() =>
        {
            var own = Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("FBF23B40-E3F0-101B-8488-00AA003E56F8"))!)!;
            if (((IPersistFile)own).Load(path, 2) >= 0) foreach (var (file, index) in steps) if (((IShellLinkW)own).SetIconLocation(file, index) >= 0) ((IPersistFile)own).Save(null, true);
        });
        var onDesktop = new[] { Environment.SpecialFolder.DesktopDirectory, Environment.SpecialFolder.CommonDesktopDirectory }.Any(d => string.Equals(Path.GetDirectoryName(path), Environment.GetFolderPath(d), StringComparison.OrdinalIgnoreCase));
        for (var tries = 5; onDesktop && !heard && tries > 0; tries--)                 // Explorer turns callers away while it is busy
        {
            if (tries < 5) Thread.Sleep(200);
            Quietly(() =>
            {
                if (DesktopView.Automation() is not { } desktop) return;                                   // these objects live inside Explorer
                object? Get(object o, string name) => o.GetType().InvokeMember(name, BindingFlags.GetProperty, null, o, null);
                object? Call(object o, string name, params object[] with) => o.GetType().InvokeMember(name, BindingFlags.InvokeMethod, null, o, with);
                if (Get(desktop, "Document") is not { } view || Get(view, "Folder") is not { } folder || Call(folder, "ParseName", Path.GetFileName(path)) is not { } item) return;
                if (!string.Equals(Get(item, "Path") as string, path, StringComparison.OrdinalIgnoreCase) || Get(item, "GetLink") is not { } link) return;
                foreach (var (file, index) in steps) { Call(link, "SetIconLocation", file, index); Call(link, "Save"); }
                heard = true;
            });
        }
        Quietly(() => { if (!File.ReadAllBytes(path).AsSpan().SequenceEqual(wanted)) File.WriteAllBytes(path, wanted); }); return heard;
    }
    static void Quietly(Action act) { try { act(); } catch (Exception e) when (e is COMException or TargetInvocationException or IOException or UnauthorizedAccessException or InvalidCastException or InvalidOperationException or ArgumentException or MissingMethodException or NotImplementedException) { } }

    public static void Refresh(string path) => Native.SHChangeNotify(0x2000, 5, path, IntPtr.Zero);      // SHCNE_UPDATEITEM

    internal static void Create(string path, string target)
    {
        var link = New(); Native.Check(link.SetPath(target)); Native.Check(((IPersistFile)link).Save(path, true));
    }

    public static (string File, int Index) Split(string location)
    {
        var comma = location.LastIndexOf(',');
        return comma > 0 && int.TryParse(location[(comma + 1)..], out var n) ? (location[..comma].Trim('"'), n) : (location.Trim('"'), 0);
    }

    static string Ini(string path, string key) { var s = new StringBuilder(4096); _ = Native.GetPrivateProfileStringW("InternetShortcut", key, "", s, s.Capacity, path); return s.ToString(); }
    static void Write(string path, string key, string? value) { if (!Native.WritePrivateProfileStringW("InternetShortcut", key, value, path)) throw new UnauthorizedAccessException(path); }
}
