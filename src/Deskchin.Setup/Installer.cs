using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using Microsoft.Win32;
namespace Deskchin.Setup;

/// <summary>Where things go. Tests use their own places, so they never touch a real installation.</summary>
sealed class Place
{
    static string Of(Environment.SpecialFolder f) => Environment.GetFolderPath(f);
    public string Folder = Path.Combine(Of(Environment.SpecialFolder.LocalApplicationData), "Programs", "Deskchin");
    public string StartMenu = Of(Environment.SpecialFolder.Programs), Desktop = Of(Environment.SpecialFolder.DesktopDirectory);
    public string Data = Path.Combine(Of(Environment.SpecialFolder.LocalApplicationData), "Deskchin");
    public string Key = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\Deskchin";
    public string App => Path.Combine(Folder, "Deskchin.exe");
    public string List => Path.Combine(Folder, "files.txt");
    public const string Remover = "Uninstall.exe", Link = "Deskchin.lnk";

    /// <summary>The folder and language of the Deskchin that is already here, if any.</summary>
    public (string Folder, string Version, string Language)? Installed()
    {
        using var k = Registry.CurrentUser.OpenSubKey(Key); return k?.GetValue("InstallLocation") is string f && File.Exists(Path.Combine(f, "Deskchin.exe")) ? (f, k.GetValue("DisplayVersion") as string ?? "", k.GetValue("Language") as string ?? "en") : null;
    }
}

enum Trouble { Open, Space, Denied, Damaged, WrongWindows, Other }
sealed class SetupException : Exception { public Trouble Why; public SetupException(Trouble why, Exception? inner = null) : base(why.ToString(), inner) => Why = why; }

static class Installer
{
    /// <summary>x64, arm64 or x86: what this Windows really runs on, even when this program is emulated.</summary>
    public static string Machine()
    {
        try { if (IsWow64Process2(new IntPtr(-1), out _, out var m)) return m == 0xAA64 ? "arm64" : m == 0x8664 ? "x64" : "x86"; } catch (EntryPointNotFoundException) { }
        return Environment.Is64BitOperatingSystem ? "x64" : "x86";
    }

    /// <summary>The best build inside this setup for this PC, or null when it was made for another one.</summary>
    public static string? Fit(IEnumerable<string> builds, string machine)
    {
        var has = builds.ToList(); var order = machine == "arm64" ? new[] { "arm64", "x64", "x86" } : machine == "x64" ? new[] { "x64", "x86" } : new[] { "x86" };
        return order.FirstOrDefault(has.Contains);
    }

    public static void Install(Package package, Place place, string language, bool desktopIcon, Action<double>? progress = null) => Guard(() =>
    {
        var build = Fit(package.Builds, Machine()) ?? throw new SetupException(Trouble.WrongWindows);
        Directory.CreateDirectory(place.Folder); var fresh = Path.Combine(place.Folder, ".new"); if (Directory.Exists(fresh)) Directory.Delete(fresh, true);
        if (Free(place.Folder) is { } free && free < package.SizeOf(build) + (32 << 20)) throw new SetupException(Trouble.Space);
        List<string> names;
        try
        {
            names = package.Unpack(build, fresh, p => progress?.Invoke(p * .94));          // the old version stays whole until the new one is checked
            Close(place.App); foreach (var old in Listed(place)) Delete(Path.Combine(place.Folder, old));
            foreach (var n in names) { var to = Path.Combine(place.Folder, n); Delete(to); File.Move(Path.Combine(fresh, n), to); }
        }
        finally { try { Directory.Delete(fresh, true); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } }
        File.WriteAllLines(place.List, names);
        Directory.CreateDirectory(place.StartMenu); Shortcut.Write(Path.Combine(place.StartMenu, Place.Link), place.App, Say.About(language));
        if (desktopIcon) Shortcut.Write(Path.Combine(place.Desktop, Place.Link), place.App, Say.About(language));
        Register(package, place, language, names.Sum(n => new FileInfo(Path.Combine(place.Folder, n)).Length));
        var settings = Path.Combine(place.Data, "settings.json"); if (!File.Exists(settings)) { Directory.CreateDirectory(place.Data); File.WriteAllText(settings, $"{{ \"Language\": \"{language}\" }}"); }
        progress?.Invoke(1);
    });

    static void Register(Package package, Place place, string language, long size)
    {
        using var k = Registry.CurrentUser.CreateSubKey(place.Key); var remover = "\"" + Path.Combine(place.Folder, Place.Remover) + "\"";
        foreach (var (name, value) in new (string, object)[] { ("DisplayName", "Deskchin"), ("DisplayVersion", package.Version), ("Publisher", "ItzBamdad"), ("DisplayIcon", place.App), ("InstallLocation", place.Folder), ("UninstallString", remover), ("QuietUninstallString", remover + " --silent"), ("URLInfoAbout", "https://github.com/ItzBamdad/deskchin"), ("Language", language), ("EstimatedSize", (int)(size >> 10)), ("NoModify", 1), ("NoRepair", 1) }) k.SetValue(name, value);
    }

    /// <summary>Gives changed icons their own look back first. False means some kept the new look, because Windows' admin question was declined.</summary>
    public static bool PutIconsBack(Place place)
    {
        if (!File.Exists(place.App) || !File.Exists(Path.Combine(place.Data, "changed-icons.json"))) return true;
        Guard(() => Close(place.App));
        try { using var p = Process.Start(new ProcessStartInfo(place.App, "--put-icons-back") { UseShellExecute = false }); p.WaitForExit(); return p.ExitCode == 0; } catch (System.ComponentModel.Win32Exception) { return false; }
    }

    /// <summary>Removes only what the installer wrote. The folder goes too, unless something else is in it.</summary>
    public static void Remove(Place place, bool settingsToo, Action<double>? progress = null) => Guard(() =>
    {
        Close(place.App); var files = Listed(place).ToList(); var i = 0;
        foreach (var n in files) { var f = Path.Combine(place.Folder, n); if (n != Place.Remover) Delete(f); progress?.Invoke(++i / (files.Count + 2.0)); }
        foreach (var link in new[] { Path.Combine(place.StartMenu, Place.Link), Path.Combine(place.Desktop, Place.Link) }) if (File.Exists(link) && string.Equals(Shortcut.Target(link), place.App, StringComparison.OrdinalIgnoreCase)) File.Delete(link);
        File.Delete(place.List); Leave(Path.Combine(place.Folder, Place.Remover)); if (Directory.Exists(place.Folder) && !Directory.EnumerateFileSystemEntries(place.Folder).Any()) Directory.Delete(place.Folder);
        Registry.CurrentUser.DeleteSubKeyTree(place.Key, false);
        if (settingsToo && Directory.Exists(place.Data)) Directory.Delete(place.Data, true);
        progress?.Invoke(1);
    });

    static IEnumerable<string> Listed(Place p) => File.Exists(p.List) ? File.ReadAllLines(p.List).Where(n => n.Length > 0 && n == Path.GetFileName(n)) : Enumerable.Empty<string>();

    /// <summary>A running program cannot delete itself, but Windows lets it be moved. It goes to the temp folder and a hidden command clears it afterwards.</summary>
    static void Leave(string file)
    {
        if (!File.Exists(file)) return;
        try { File.Delete(file); return; } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        var name = "deskchin-" + Guid.NewGuid().ToString("N") + ".tmp"; var to = Path.Combine(Path.GetTempPath(), name);
        if (!string.Equals(Path.GetPathRoot(to), Path.GetPathRoot(file), StringComparison.OrdinalIgnoreCase)) to = Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(file)!)!, name);
        File.Move(file, to);
        Process.Start(new ProcessStartInfo("cmd.exe", $"/d /c for /l %i in (1,1,30) do @(ping -n 3 127.0.0.1 >nul & del /f /q \"{to}\" 2>nul & if not exist \"{to}\" exit)") { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = Path.GetTempPath() })?.Dispose();
    }

    /// <summary>Windows and virus scanners hold on to a program for a moment after it closes, so a locked file gets a few more tries.</summary>
    static void Delete(string file)
    {
        for (var left = 20; ; left--) try { File.Delete(file); return; } catch (Exception e) when (left > 0 && (e is IOException && (e.HResult & 0xFFFF) is 32 or 33 || e is UnauthorizedAccessException && File.Exists(file))) { Thread.Sleep(250); }
    }

    /// <summary>Asks a running Deskchin to close, the same way its own close button does.</summary>
    static void Close(string app)
    {
        foreach (var p in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(app)))
            using (p)
            {
                if (!string.Equals(PathOf(p), app, StringComparison.OrdinalIgnoreCase)) continue;
                try { p.CloseMainWindow(); if (!p.WaitForExit(8000)) throw new SetupException(Trouble.Open); } catch (InvalidOperationException) { }      // already gone
            }
    }
    static string? PathOf(Process p) { try { var s = new StringBuilder(1024); var n = s.Capacity; return QueryFullProcessImageNameW(p.Handle, 0, s, ref n) ? s.ToString() : null; } catch (Exception e) when (e is InvalidOperationException or System.ComponentModel.Win32Exception) { return null; } }
    static long? Free(string folder) => GetDiskFreeSpaceExW(folder, out var free, IntPtr.Zero, IntPtr.Zero) ? free : null;

    static void Guard(Action work)
    {
        try { work(); }
        catch (SetupException) { throw; }
        catch (UnauthorizedAccessException e) { throw new SetupException(Trouble.Denied, e); }
        catch (InvalidDataException e) { throw new SetupException(Trouble.Damaged, e); }
        catch (IOException e) { throw new SetupException((e.HResult & 0xFFFF) is 112 or 39 ? Trouble.Space : (e.HResult & 0xFFFF) is 32 or 33 ? Trouble.Open : Trouble.Other, e); }
        catch (COMException e) { throw new SetupException(Trouble.Other, e); }
    }

    [DllImport("kernel32.dll")] static extern bool IsWow64Process2(IntPtr p, out ushort process, out ushort machine);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageNameW(IntPtr p, uint flags, StringBuilder name, ref int size);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool GetDiskFreeSpaceExW(string folder, out long free, IntPtr total, IntPtr all);
}

static class Shortcut
{
    public static void Write(string link, string target, string about)
    {
        var l = (IShellLinkW)new ShellLink(); l.SetPath(target); l.SetWorkingDirectory(Path.GetDirectoryName(target)!); l.SetDescription(about); ((System.Runtime.InteropServices.ComTypes.IPersistFile)l).Save(link, true);
        SHChangeNotify(0x2, 5, link, IntPtr.Zero);
    }
    public static string Target(string link)
    {
        try { var l = (IShellLinkW)new ShellLink(); ((System.Runtime.InteropServices.ComTypes.IPersistFile)l).Load(link, 0); var s = new StringBuilder(1024); l.GetPath(s, s.Capacity, IntPtr.Zero, 0); return s.ToString(); } catch (COMException) { return ""; }
    }
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern void SHChangeNotify(int e, uint flags, string a, IntPtr b);
    [ComImport, Guid("00021401-0000-0000-C000-000000000046")] class ShellLink { }
    [ComImport, Guid("000214F9-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellLinkW
    {
        void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder path, int size, IntPtr find, uint flags); void _1(); void _2(); void _3();
        void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string s); void _4(); void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string s);
        void _5(); void _6(); void _7(); void _8(); void _9(); void _10(); void _11(); void _12(); void _13(); void _14(); void SetPath([MarshalAs(UnmanagedType.LPWStr)] string s);
    }
}
