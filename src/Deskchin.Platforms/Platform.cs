using Deskchin.Core;
using Deskchin.Render;
using Deskchin.Shared;
namespace Deskchin.Platforms;

/// <summary>Picks the desktop Deskchin is running on.</summary>
public static class Platform
{
    public static (IDesktop Desktop, Os Os) Connect(string dataFolder)
    {
        // Scripts and settings need plain numbers. A Persian system would write 1.5 as 1٫5.
        System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        if (OperatingSystem.IsMacOS()) return (new Mac.MacDesktop(dataFolder), Os.Mac);
        var name = (Environment.GetEnvironmentVariable("XDG_CURRENT_DESKTOP") ?? "").ToUpperInvariant().Split(':');
        if (name.Contains("KDE")) return (new Linux.KdeDesktop(dataFolder), Os.Kde);
        if (name.Contains("GNOME") || name.Contains("UBUNTU")) return (new Linux.GnomeDesktop(dataFolder), Os.Gnome);
        return (new Unsupported(), Os.Gnome);
    }

    /// <summary>True when the user asked the system for less movement on screen.</summary>
    public static bool LessMotion(Os os) => os switch
    {
        Os.Mac => Command.Run("defaults", ["read", "com.apple.universalaccess", "reduceMotion"]).Out.Trim() == "1",
        Os.Gnome => Command.Run("gsettings", ["get", "org.gnome.desktop.interface", "enable-animations"]).Out.Trim() == "false",
        Os.Kde => Linux.KdeDesktop.NoAnimations, _ => false,
    };

    /// <summary>A desktop Deskchin cannot talk to yet, such as Xfce or Cinnamon.</summary>
    sealed class Unsupported : IDesktop
    {
        static DesktopException No => new(Trouble.NoIcons);
        public DesktopState Read() => throw No;
        public (Picture Picture, string Stamp) Wallpaper(Screen on) => throw No;
        public Picture? Artwork(string path, int size) => null;
        public IReadOnlyList<string> Move(IReadOnlyDictionary<string, Spot> spots, bool? snap) => throw No;
        public IReadOnlyList<string> Restore(Snapshot snapshot) => throw No;
        public IIconChanger Icons { get; } = new Nothing();
        public Task<T> Run<T>(Func<T> work) => Task.Run(work);
    }
    sealed class Nothing : IIconChanger
    {
        public bool Any => false; public bool IsChanged(string path) => false; public bool CanChange(DesktopIcon icon) => false; public bool NeedsAdmin(DesktopIcon icon) => false; public bool ShowsElsewhere(DesktopState state) => false;
        public Picture? Original(string path) => null;
        public ChangeResult Apply(DesktopState state, Func<DesktopIcon, Picture, Func<int, Picture>> draw) => new(0, 0, 0);
        public ChangeResult Restore() => new(0, 0, 0);
    }
}
