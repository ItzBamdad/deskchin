using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
namespace Deskchin.Setup;

/// <summary>
/// DeskchinSetup.exe               shows the window
///   --silent                      no window; exit code 0 means it worked
///   --lang=fa|en  --dir=...  --no-desktop-icon
/// Uninstall.exe [--silent]        the same program without files in it
/// --pack out.exe x64=folder ...   used by packaging/windows.ps1
/// </summary>
static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
        var self = Assembly.GetExecutingAssembly(); var me = self.Location; string? Value(string name) => args.FirstOrDefault(a => a.StartsWith(name + "=", StringComparison.Ordinal))?.Substring(name.Length + 1);
        if (args.Length > 2 && args[0] == "--pack") { Package.Create(me, args[1], self.GetName().Version.ToString(3), args.Skip(2).Select(a => a.Split(new[] { '=' }, 2)).Select(a => (a[0], a[1]))); return 0; }

        Package? package = null; var broken = false; try { package = Package.Open(me); } catch (Exception e) when (e is IOException or ArgumentException) { broken = true; }
        var place = new Place(); var here = place.Installed(); var language = Value("--lang") ?? here?.Language; var remove = package is null && !broken;
        if (remove) place.Folder = Path.GetDirectoryName(me)!; else if (here is { } h) place.Folder = h.Folder; else if (Value("--dir") is { Length: > 0 } dir) place.Folder = Path.GetFullPath(dir);

        if (args.Contains("--silent"))
            try
            {
                if (broken) return 2; if (!remove) { Installer.Install(package!, place, language ?? "en", !args.Contains("--no-desktop-icon")); return 0; }
                if (!File.Exists(place.List)) return 3; if (!Installer.PutIconsBack(place)) return 4; Installer.Remove(place, false); return 0;
            }
            catch (SetupException e) { return 10 + (int)e.Why; }

        // Without files behind it and outside an installed folder, this is a download that was cut short.
        if (remove && !File.Exists(place.List)) broken = true;
        var app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose }; var window = new SetupWindow(place, package, language); if (broken) window.Fail(Trouble.Damaged, null); return app.Run(window);
    }
}
