namespace Deskchin.Shell;

/// <summary>
/// Gives Deskchin its own taskbar button. The button then follows the window's icon, so switching the theme switches it too.
/// Do not add a RelaunchIconResource to the window: Windows 11 then keeps showing the first icon.
/// </summary>
public static class TaskbarIcon
{
    public static void Register() => _ = Native.SetCurrentProcessExplicitAppUserModelID("ItzBamdad.Deskchin");
}
