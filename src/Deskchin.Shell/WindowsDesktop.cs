using Deskchin.Core;
using Deskchin.Render;
using Deskchin.Shared;
namespace Deskchin.Shell;

/// <summary>The Windows desktop, as the shared part of Deskchin sees it.</summary>
public sealed class WindowsDesktop(string dataFolder) : IDesktop
{
    public DesktopState Read() => DesktopView.Read();
    public (Picture Picture, string Stamp) Wallpaper(Screen on) => Shell.Wallpaper.Read(on);
    public Picture? Artwork(string path, int size) => DesktopView.Artwork(path, size);
    public IReadOnlyList<string> Move(IReadOnlyDictionary<string, Spot> spots, bool? snap) => DesktopView.Move(spots, snap);
    public IReadOnlyList<string> Restore(Snapshot snapshot) => DesktopView.Restore(snapshot);
    public IIconChanger Icons { get; } = new Changer(new(dataFolder));

    /// <summary>Windows' shell objects need a single-threaded apartment, and drawing should not freeze the window.</summary>
    public Task<T> Run<T>(Func<T> work)
    {
        var done = new TaskCompletionSource<T>(); var t = new Thread(() => { try { done.SetResult(work()); } catch (Exception e) { done.SetException(e); } }) { IsBackground = false };
        t.SetApartmentState(ApartmentState.STA); t.Start(); return done.Task;
    }

    sealed class Changer(IconChanger icons) : IIconChanger
    {
        public bool Any => icons.Any;
        public bool IsChanged(string path) => icons.IsChanged(path);
        public bool CanChange(DesktopIcon icon) => IconChanger.CanChange(icon);
        public bool NeedsAdmin(DesktopIcon icon) => icons.NeedsAdmin(icon);
        public bool ShowsElsewhere(DesktopState s) => IconSizes.SameAsTaskbar(s.IconSize, DesktopView.ExplorerScale() ?? s.Scale);
        public Picture? Original(string path) => icons.Original(path);
        public ChangeResult Apply(DesktopState s, Func<DesktopIcon, Picture, Func<int, Picture>> draw) => icons.Apply(s.Icons, IconSizes.For(s.IconSize, DesktopView.ExplorerScale() ?? s.Scale), draw, IconChanger.AskWindows);
        public ChangeResult Restore() => icons.Restore(IconChanger.AskWindows);
    }
}
