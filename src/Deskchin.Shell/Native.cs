using System.Runtime.InteropServices;
using System.Text;
namespace Deskchin.Shell;

[StructLayout(LayoutKind.Sequential)] struct Point { public int X, Y; }
[StructLayout(LayoutKind.Sequential)] struct Size { public int Cx, Cy; }
[StructLayout(LayoutKind.Sequential)] struct Rect { public int Left, Top, Right, Bottom; }
[StructLayout(LayoutKind.Sequential)] struct Bitmap { public int Type, Width, Height, WidthBytes; public ushort Planes, BitsPixel; public IntPtr Bits; }
[StructLayout(LayoutKind.Sequential)] struct BitmapInfo { public int Size, Width, Height; public short Planes, BitCount; public int Compression, SizeImage, XPels, YPels, Used, Important, Palette; }
[StructLayout(LayoutKind.Sequential)] struct MonitorInfo { public int Size; public Rect Monitor, Work; public int Flags; }
[StructLayout(LayoutKind.Sequential)] struct IconInfo { public int Icon, X, Y; public IntPtr Mask, Color; }

static class Native
{
    [DllImport("user32.dll")] public static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32.dll")] public static extern int ReleaseDC(IntPtr h, IntPtr dc);
    [DllImport("user32.dll")] public static extern bool ClientToScreen(IntPtr h, ref Point p);
    public delegate bool MonitorProc(IntPtr monitor, IntPtr dc, IntPtr rect, IntPtr data);
    [DllImport("user32.dll")] public static extern bool EnumDisplayMonitors(IntPtr dc, IntPtr clip, MonitorProc each, IntPtr data);
    [DllImport("user32.dll")] public static extern bool GetMonitorInfoW(IntPtr m, ref MonitorInfo info);
    [DllImport("user32.dll")] public static extern bool DestroyIcon(IntPtr h);
    [DllImport("user32.dll")] public static extern bool GetIconInfo(IntPtr icon, out IconInfo info);
    [DllImport("user32.dll")] public static extern int GetDpiForSystem();
    [DllImport("user32.dll")] public static extern int GetDpiForWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern IntPtr GetWindowDpiAwarenessContext(IntPtr h);
    [DllImport("user32.dll")] public static extern int GetAwarenessFromDpiAwarenessContext(IntPtr context);
    [DllImport("user32.dll")] public static extern int GetSystemDpiForProcess(IntPtr process);
    [DllImport("user32.dll")] public static extern int GetWindowThreadProcessId(IntPtr h, out int process);
    [DllImport("kernel32.dll")] public static extern IntPtr OpenProcess(uint access, bool inherit, int id);
    [DllImport("kernel32.dll")] public static extern bool CloseHandle(IntPtr h);
    [DllImport("gdi32.dll")] public static extern int GetObjectW(IntPtr h, int size, out Bitmap b);
    [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr h);
    [DllImport("gdi32.dll")] public static extern int GetDIBits(IntPtr dc, IntPtr bitmap, uint start, uint lines, byte[] bits, ref BitmapInfo info, uint usage);
    [DllImport("shell32.dll")] public static extern int SHCreateItemWithParent(IntPtr parent, [MarshalAs(UnmanagedType.IUnknown)] object folder, IntPtr pidl, ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object item);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] public static extern int SHCreateItemFromParsingName(string path, IntPtr bind, ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object item);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] public static extern int SHDefExtractIconW(string file, int index, uint flags, out IntPtr large, IntPtr small, uint size);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] public static extern void SHChangeNotify(int e, uint flags, string? a, IntPtr b);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] public static extern int Shell_GetCachedImageIndexW(string path, int index, uint flags);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] public static extern void SHUpdateImageW(string path, int index, uint flags, int cached);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] public static extern int SetCurrentProcessExplicitAppUserModelID(string id);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] public static extern int GetPrivateProfileStringW(string section, string key, string fallback, StringBuilder value, int size, string file);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] public static extern bool WritePrivateProfileStringW(string section, string key, string? value, string file);

    public static void Check(int hr) { if (hr < 0) Marshal.ThrowExceptionForHR(hr); }
}

// COM interfaces. Methods named _n are slots we never call; they only keep the order right.
[ComImport, Guid("85CB6900-4D95-11CF-960C-0080C7F4EE85"), InterfaceType(ComInterfaceType.InterfaceIsDual)]
interface IShellWindows
{
    void _1(); void _2(); void _3(); void _4(); void _5(); void _6(); void _7(); void _8();
    [PreserveSig] int FindWindowSW(ref object location, ref object? root, int kind, out int hwnd, int options, [MarshalAs(UnmanagedType.IDispatch)] out object? window);
}

[ComImport, Guid("6D5140C1-7436-11CE-8034-00AA006009FA"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IServices { [PreserveSig] int QueryService(ref Guid service, ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object o); }

[ComImport, Guid("000214E2-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IShellBrowser
{
    void _1(); void _2(); void _3(); void _4(); void _5(); void _6(); void _7(); void _8(); void _9(); void _10(); void _11(); void _12();
    [PreserveSig] int QueryActiveShellView([MarshalAs(UnmanagedType.IUnknown)] out object view);
}

[ComImport, Guid("000214E3-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IShellView { [PreserveSig] int GetWindow(out IntPtr hwnd); void _1(); }

[ComImport, Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IShellItem { void _1(); void _2(); [PreserveSig] int GetDisplayName(uint kind, out IntPtr name); [PreserveSig] int GetAttributes(uint mask, out uint attributes); }

[ComImport, Guid("BCC18B79-BA16-442F-80C4-8A59C30C463B"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IShellItemImageFactory { [PreserveSig] int GetImage(Size size, int flags, out IntPtr bitmap); }

[ComImport, Guid("1AF3A467-214F-4298-908E-06B03E0B39F9"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IFolderView2
{
    void _1(); void _2();
    [PreserveSig] int GetFolder(ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object folder);
    [PreserveSig] int Item(int index, out IntPtr pidl);
    [PreserveSig] int ItemCount(uint flags, out int count);
    void _3(); void _4(); void _5();
    [PreserveSig] int GetItemPosition(IntPtr pidl, out Point p);
    [PreserveSig] int GetSpacing(out Point p);
    void _6(); void _7(); void _8();
    [PreserveSig] int SelectAndPositionItems(uint count, [In, MarshalAs(UnmanagedType.LPArray)] IntPtr[] pidls, [In, MarshalAs(UnmanagedType.LPArray)] Point[] points, uint flags);
    void _9(); void _10(); void _11(); void _12(); void _13(); void _14(); void _15();
    [PreserveSig] int SetCurrentFolderFlags(uint mask, uint flags);
    [PreserveSig] int GetCurrentFolderFlags(out uint flags);
    void _16(); void _17(); void _18(); void _19(); void _20(); void _21(); void _22(); void _23(); void _24(); void _25();
    [PreserveSig] int GetViewModeAndIconSize(out int mode, out int size);
}

[ComImport, Guid("000214F9-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IShellLinkW
{
    [PreserveSig] int GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder path, int size, IntPtr find, uint flags);
    void _1(); void _2(); void _3(); void _4(); void _5(); void _6(); void _7(); void _8(); void _9(); void _10(); void _11(); void _12();
    [PreserveSig] int GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder path, int size, out int index);
    [PreserveSig] int SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string path, int index);
    void _13(); void _14();
    [PreserveSig] int SetPath([MarshalAs(UnmanagedType.LPWStr)] string path);
}

[ComImport, Guid("0000010B-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IPersistFile
{
    void _1(); void _2();
    [PreserveSig] int Load([MarshalAs(UnmanagedType.LPWStr)] string path, uint mode);
    [PreserveSig] int Save([MarshalAs(UnmanagedType.LPWStr)] string? path, [MarshalAs(UnmanagedType.Bool)] bool remember);
    void _3(); void _4();
}

[ComImport, Guid("B92B56A9-8B55-4E14-9A89-0199BBB6F93B"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IDesktopWallpaper
{
    void _1();
    [PreserveSig] int GetWallpaper([MarshalAs(UnmanagedType.LPWStr)] string? monitor, out IntPtr path);
    [PreserveSig] int GetMonitorDevicePathAt(uint index, out IntPtr id);
    [PreserveSig] int GetMonitorDevicePathCount(out uint count);
    [PreserveSig] int GetMonitorRECT([MarshalAs(UnmanagedType.LPWStr)] string monitor, out Rect r);
    void _2();
    [PreserveSig] int GetBackgroundColor(out uint color);
    void _3();
    [PreserveSig] int GetPosition(out int position);
}
