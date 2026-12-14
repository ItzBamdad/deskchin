using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using Deskchin.Shared;
using Deskchin.Shell;
namespace Deskchin.App;

public partial class App : Application
{
    Mutex? _single;

    /// <summary>True for the tool that takes the README pictures: it only needs the styles and opens its own windows.</summary>
    internal bool StylesOnly { get; init; }

    /// <summary>A crash leaves a readable note next to the settings instead of vanishing.</summary>
    public App() => AppDomain.CurrentDomain.UnhandledException += (_, x) =>
    {
        try
        {
            Directory.CreateDirectory(Settings.Folder);
            File.WriteAllText(Path.Combine(Settings.Folder, "crash.txt"), $"{DateTime.UtcNow:u} Deskchin {typeof(App).Assembly.GetName().Version}\n{x.ExceptionObject}");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    };

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e); if (StylesOnly) return;
        if (e.Args is ["--set-public-icons", var job]) { Shutdown(IconChanger.RunJob(job)); return; }       // the admin helper: no window, one job, done
        if (e.Args is ["--put-icons-back"]) { var r = new WindowsDesktop(Settings.Folder).Icons.Restore(); Shutdown(r.Refused + r.Skipped == 0 ? 0 : 1); return; }       // the uninstaller asks for this

        _single = new Mutex(true, "Local\\ItzBamdad.Deskchin", out var first);
        if (!first) { ShowOther(); Shutdown(); return; }
        TaskbarIcon.Register();
        MainWindow = new MainWindow(Settings.Load()); MainWindow.Show();
    }

    static void ShowOther()
    {
        using var me = Process.GetCurrentProcess();
        foreach (var p in Process.GetProcessesByName(me.ProcessName)) using (p) if (p.Id != me.Id && p.MainWindowHandle != IntPtr.Zero) { ShowWindow(p.MainWindowHandle, 9); SetForegroundWindow(p.MainWindowHandle); }
    }
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int how);
}
