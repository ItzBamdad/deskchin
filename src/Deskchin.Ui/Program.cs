using System.IO.Pipes;
using Avalonia;
using Deskchin.Platforms;
using Deskchin.Shared;
namespace Deskchin.Ui;

static class Program
{
    // Short, because macOS allows only about a hundred characters for the whole address.
    static readonly string Door = "Deskchin." + Environment.UserName;

    [STAThread]
    public static int Main(string[] args)
    {
        AppDomain.CurrentDomain.UnhandledException += (_, x) => NoteCrash(x.ExceptionObject);
        if (Knock()) return 0;
        var (desktop, os) = Platform.Connect(Settings.Folder); Text.On = os; App.Desktop = desktop;
        return BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>().UsePlatformDetect();

    /// <summary>A crash leaves a readable note next to the settings instead of vanishing.</summary>
    static void NoteCrash(object what)
    {
        try
        {
            Directory.CreateDirectory(Settings.Folder);
            File.WriteAllText(Path.Combine(Settings.Folder, "crash.txt"), $"{DateTime.UtcNow:u} Deskchin {typeof(App).Assembly.GetName().Version}\n{what}");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }

    /// <summary>Two Deskchins would overwrite each other's history. The second one asks the first to come forward, and leaves.</summary>
    static bool Knock()
    {
        try { using var pipe = new NamedPipeClientStream(".", Door, PipeDirection.Out); pipe.Connect(150); pipe.WriteByte(1); return true; } catch (Exception e) when (e is TimeoutException or IOException or UnauthorizedAccessException) { return false; }
    }

    public static async Task Answer(Action show)
    {
        while (true)
            try { await using var pipe = new NamedPipeServerStream(Door, PipeDirection.In, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous); await pipe.WaitForConnectionAsync(); show(); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return; }
    }
}
