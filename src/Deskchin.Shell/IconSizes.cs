namespace Deskchin.Shell;

/// <summary>
/// Which pictures inside an .ico carry the new look. Windows uses desktop shortcuts to represent their app elsewhere,
/// so a shortcut's icon also shows up on the taskbar and in Start. Those places ask for a smaller picture than the
/// desktop does. Only the desktop's size is redrawn; every other size keeps the original artwork.
/// </summary>
public sealed record IconSizes(IReadOnlyList<int> Redrawn, IReadOnlyList<int> Original)
{
    /// <param name="desktop">Size of the desktop's icons in real pixels.</param>
    /// <param name="scale">Display scaling when Explorer started, 1.5 for 150 %. Changing it later makes the icons bigger, but not these four sizes.</param>
    public static IconSizes For(int desktop, double scale)
    {
        // Windows keeps icons in four sizes and scales from the next one up: 16, 32 and 48 times the display scaling, then 256.
        int small = Round(16 * scale), taskbar = Round(32 * scale), usual = Round(48 * scale);
        // Between 16 and 32 the taskbar shows the same picture anyway, and at 125 % or 175 % Windows skips to a bigger one, so all of those are redrawn.
        var (above, upTo) = desktop <= small ? (0, small) : desktop <= taskbar ? (small, int.MaxValue) : desktop <= usual ? (taskbar, usual) : (usual, int.MaxValue);
        var all = new[] { 16, 20, 24, 32, 40, 48, 64, 96, 128, 256, small, taskbar, usual, desktop }.Where(n => n is > 0 and <= 256).Distinct().Order().ToList();
        return new(all.Where(n => n > above && n <= upTo).ToList(), all.Where(n => n <= above || n > upTo).ToList());
    }
    /// <summary>
    /// The same sizes, all in the new look. For web shortcuts: Windows often shows a smaller picture of theirs than the desktop's size,
    /// and Start has its own copy of the file, so nothing else changes with them.
    /// </summary>
    public IconSizes Everywhere => new(Redrawn.Concat(Original).Order().ToList(), []);

    static int Round(double n) => (int)Math.Round(n);

    /// <summary>True when the desktop shows icons as small as the taskbar's, so the two cannot look different.</summary>
    public static bool SameAsTaskbar(int desktop, double scale) => desktop <= Round(32 * scale);
}
