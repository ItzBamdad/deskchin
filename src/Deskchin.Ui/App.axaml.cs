using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using Deskchin.Shared;
namespace Deskchin.Ui;

public partial class App : Application
{
    /// <summary>The desktop to work on. Tests put a pretend one here.</summary>
    public static IDesktop Desktop { get; set; } = null!;

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime life)
        {
            var window = new MainWindow(Settings.Load(), Desktop); life.MainWindow = window;
            _ = Program.Answer(() => Dispatcher.UIThread.Post(() => { if (window.WindowState == WindowState.Minimized) window.WindowState = WindowState.Normal; window.Activate(); }));
        }
        base.OnFrameworkInitializationCompleted();
    }
}
