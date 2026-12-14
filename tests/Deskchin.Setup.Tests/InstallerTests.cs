using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using Microsoft.Win32;
using Xunit;
namespace Deskchin.Setup.Tests;

/// <summary>Real installs into a temp folder with their own registry key. Nothing of a real Deskchin is touched.</summary>
public sealed class InstallerTests : IDisposable
{
    readonly string _root = Path.Combine(Path.GetTempPath(), "deskchin-setup-" + Guid.NewGuid().ToString("N")); readonly Place _place;
    static string Program => typeof(Place).Assembly.Location;

    public InstallerTests()
    {
        _place = new Place { Folder = In("app"), StartMenu = In("start"), Desktop = In("desktop"), Data = In("data"), Key = @"Software\DeskchinTests\" + Path.GetFileName(_root) };
        foreach (var d in new[] { "start", "desktop" }) Directory.CreateDirectory(In(d));
    }
    string In(string name) => Path.Combine(_root, name);
    public void Dispose() { Registry.CurrentUser.DeleteSubKeyTree(_place.Key, false); Directory.Delete(_root, true); }

    Package Make(string version, params (string Build, (string Name, byte[] Data)[] Files)[] builds)
    {
        var setup = In("setup-" + version + ".exe");
        Package.Create(Program, setup, version, builds.Select((b, i) => { var f = In($"{version}-{b.Build}"); Directory.CreateDirectory(f); foreach (var (n, d) in b.Files) File.WriteAllBytes(Path.Combine(f, n), d); return (b.Build, f); }).ToList()); return Package.Open(setup)!;
    }
    static byte[] Bytes(int n, int seed) { var b = new byte[n]; new Random(seed).NextBytes(b); return b; }
    Package Normal(string version = "1.0.0", string text = "app", string extra = "a.dll") => Make(version, ("x64", new[] { ("Deskchin.exe", Encoding.UTF8.GetBytes(text + " x64")), (extra, Bytes(3_000_000, 1)) }), ("arm64", new[] { ("Deskchin.exe", Encoding.UTF8.GetBytes(text + " arm64")), (extra, Bytes(99, 2)) }),
        ("x86", new[] { ("Deskchin.exe", Encoding.UTF8.GetBytes(text + " x86")), (extra, Bytes(99, 3)) }), (Package.Shared, new[] { (Place.Remover, File.ReadAllBytes(Program)) }));

    static void Sta(Action act) { Exception? bad = null; var t = new Thread(() => { try { act(); } catch (Exception e) { bad = e; } }); t.SetApartmentState(ApartmentState.STA); t.Start(); t.Join(); if (bad is not null) throw new Xunit.Sdk.XunitException(bad.ToString()); }

    [Fact]
    public void Every_byte_comes_back_even_across_blocks()
    {
        var big = Bytes(40_000_000, 5); for (var i = 0; i < big.Length; i += 3) big[i] = 7; var p = Make("1.0.0", ("x64", new[] { ("a.bin", Bytes(5, 1)), ("b.bin", big), ("c.bin", new byte[0]), ("d.bin", Bytes(1000, 9)), ("e.bin", new byte[0]) }));
        var last = 0.0; var names = p.Unpack("x64", In("out"), s => { Assert.True(s >= last); last = s; });
        Assert.Equal(new[] { "a.bin", "b.bin", "c.bin", "d.bin", "e.bin" }, names); Assert.Equal(1, last, 6); Assert.True(big.SequenceEqual(File.ReadAllBytes(In(@"out\b.bin")))); Assert.True(Bytes(1000, 9).SequenceEqual(File.ReadAllBytes(In(@"out\d.bin")))); Assert.Equal(0, new FileInfo(In(@"out\e.bin")).Length);
    }

    [Fact]
    public void A_program_without_files_is_the_uninstaller() => Assert.Null(Package.Open(Program));

    [Theory]
    [InlineData("arm64", "arm64")] [InlineData("x64", "x64")] [InlineData("x86", "x86")]
    public void The_universal_file_fits_every_processor(string machine, string build) => Assert.Equal(build, Installer.Fit(new[] { "x64", "arm64", "x86" }, machine));

    [Fact]
    public void A_single_file_says_when_it_is_for_another_processor()
    {
        Assert.Null(Installer.Fit(new[] { "arm64" }, "x64")); Assert.Null(Installer.Fit(new[] { "x64" }, "x86")); Assert.Equal("x64", Installer.Fit(new[] { "x64" }, "arm64")); Assert.Equal("x86", Installer.Fit(new[] { "x86" }, "x64"));
    }

    [Fact]
    public void Installs_the_build_for_this_pc_with_shortcuts_and_an_entry_in_Windows_settings() => Sta(() =>
    {
        Installer.Install(Normal(), _place, "fa", true); Assert.Equal("app " + Installer.Machine(), File.ReadAllText(_place.App)); Assert.False(Directory.Exists(Path.Combine(_place.Folder, ".new")));
        Assert.Equal(_place.App, Shortcut.Target(Path.Combine(_place.StartMenu, Place.Link)), true); Assert.Equal(_place.App, Shortcut.Target(Path.Combine(_place.Desktop, Place.Link)), true);
        Assert.Equal((_place.Folder, "1.0.0", "fa"), _place.Installed()); Assert.Contains("\"fa\"", File.ReadAllText(Path.Combine(_place.Data, "settings.json")));
        using var k = Registry.CurrentUser.OpenSubKey(_place.Key); Assert.Equal("\"" + Path.Combine(_place.Folder, "Uninstall.exe") + "\"", k!.GetValue("UninstallString")); Assert.InRange((int)k.GetValue("EstimatedSize"), 1, 100_000);
    });

    [Fact]
    public void No_desktop_icon_when_it_is_not_wanted() => Sta(() => { Installer.Install(Normal(), _place, "en", false); Assert.Empty(Directory.GetFiles(_place.Desktop)); Assert.Single(Directory.GetFiles(_place.StartMenu)); });

    [Fact]
    public void An_update_replaces_the_files_and_keeps_the_settings() => Sta(() =>
    {
        Installer.Install(Normal(), _place, "fa", true); var settings = Path.Combine(_place.Data, "settings.json"); File.WriteAllText(settings, "mine"); File.Delete(Path.Combine(_place.Desktop, Place.Link));
        Installer.Install(Normal("1.1.0", "newer", "b.dll"), _place, "en", false); Assert.StartsWith("newer", File.ReadAllText(_place.App)); Assert.False(File.Exists(Path.Combine(_place.Folder, "a.dll"))); Assert.True(File.Exists(Path.Combine(_place.Folder, "b.dll"))); Assert.Equal("mine", File.ReadAllText(settings)); Assert.Equal("1.1.0", _place.Installed()!.Value.Version);
    });

    [Fact]
    public void A_damaged_download_leaves_the_old_version_alone() => Sta(() =>
    {
        Installer.Install(Normal(), _place, "en", false); Normal("1.1.0", "newer"); var file = In("setup-1.1.0.exe"); var b = File.ReadAllBytes(file); var at = (int)new FileInfo(Program).Length; for (var i = 0; i < b.Length - at - 3000; i += 97) b[at + i] ^= 0x55; File.WriteAllBytes(file, b);
        var bad = Assert.Throws<SetupException>(() => Installer.Install(Package.Open(file)!, _place, "en", false)); Assert.Equal(Trouble.Damaged, bad.Why); Assert.StartsWith("app", File.ReadAllText(_place.App)); Assert.Equal("1.0.0", _place.Installed()!.Value.Version);
    });

    [Fact]
    public void A_locked_file_is_reported_as_still_open() => Sta(() =>
    {
        Installer.Install(Normal(), _place, "en", false); using (File.Open(Path.Combine(_place.Folder, "a.dll"), FileMode.Open, FileAccess.Read, FileShare.None)) Assert.Equal(Trouble.Open, Assert.Throws<SetupException>(() => Installer.Install(Normal("1.1.0"), _place, "en", false)).Why);
        Installer.Install(Normal("1.1.0", "newer"), _place, "en", false); Assert.StartsWith("newer", File.ReadAllText(_place.App));
    });

    [Fact]
    public void Removing_takes_only_what_was_installed() => Sta(() =>
    {
        Installer.Install(Normal(), _place, "en", true); File.WriteAllText(Path.Combine(_place.Folder, "my notes.txt"), "keep"); Shortcut.Write(Path.Combine(_place.Desktop, "Other.lnk"), Program, "other");
        Installer.Remove(_place, false); Assert.Equal(new[] { "my notes.txt" }, Directory.GetFileSystemEntries(_place.Folder).Select(Path.GetFileName)); Assert.Equal(new[] { "Other.lnk" }, Directory.GetFiles(_place.Desktop).Select(Path.GetFileName)); Assert.Empty(Directory.GetFiles(_place.StartMenu)); Assert.Null(_place.Installed()); Assert.True(File.Exists(Path.Combine(_place.Data, "settings.json")));
    });

    [Fact]
    public void Removing_with_settings_leaves_nothing() => Sta(() => { Installer.Install(Normal(), _place, "en", true); Installer.Remove(_place, true); Assert.False(Directory.Exists(_place.Folder)); Assert.False(Directory.Exists(_place.Data)); Assert.Empty(Directory.GetFiles(_place.Desktop)); });

    [Fact]
    public void A_shortcut_to_another_Deskchin_stays() => Sta(() => { Installer.Install(Normal(), _place, "en", false); var link = Path.Combine(_place.Desktop, Place.Link); Shortcut.Write(link, Program, "another copy"); Installer.Remove(_place, false); Assert.True(File.Exists(link)); });
}
