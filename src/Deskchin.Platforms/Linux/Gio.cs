using System.Runtime.InteropServices;
namespace Deskchin.Platforms.Linux;

/// <summary>The few calls into GLib's GIO that Deskchin needs: notes the desktop keeps about a file, and which icon a file has.</summary>
static class Gio
{
    const string Lib = "libgio-2.0.so.0", Objects = "libgobject-2.0.so.0", Glib = "libglib-2.0.so.0";

    [DllImport(Lib)] static extern IntPtr g_file_new_for_commandline_arg([MarshalAs(UnmanagedType.LPUTF8Str)] string pathOrUri);
    [DllImport(Lib)] static extern IntPtr g_file_query_info(IntPtr file, [MarshalAs(UnmanagedType.LPUTF8Str)] string attributes, int flags, IntPtr cancel, out IntPtr error);
    [DllImport(Lib)] static extern IntPtr g_file_info_get_attribute_string(IntPtr info, [MarshalAs(UnmanagedType.LPUTF8Str)] string name);
    [DllImport(Lib)] static extern IntPtr g_file_info_get_icon(IntPtr info);
    [DllImport(Lib)] static extern IntPtr g_icon_to_string(IntPtr icon);
    [DllImport(Lib)] static extern int g_file_set_attribute(IntPtr file, [MarshalAs(UnmanagedType.LPUTF8Str)] string name, int type, IntPtr value, int flags, IntPtr cancel, out IntPtr error);
    [DllImport(Objects)] static extern void g_object_unref(IntPtr o);
    [DllImport(Glib)] static extern void g_free(IntPtr p);
    [DllImport(Glib)] static extern void g_error_free(IntPtr p);

    public static bool Available { get; } = NativeLibrary.TryLoad(Lib, out _) && NativeLibrary.TryLoad(Objects, out _);

    static T Info<T>(string file, string attributes, T nothing, Func<IntPtr, T> read)
    {
        if (!Available) return nothing;
        var f = g_file_new_for_commandline_arg(file);
        try
        {
            var info = g_file_query_info(f, attributes, 0, IntPtr.Zero, out var error); if (info == IntPtr.Zero) { if (error != IntPtr.Zero) g_error_free(error); return nothing; }
            try { return read(info); } finally { g_object_unref(info); }
        }
        finally { g_object_unref(f); }
    }

    /// <param name="file">A path, or an address such as trash:///.</param>
    public static string? Note(string file, string name) => Info(file, "metadata::" + name, null, i => Marshal.PtrToStringUTF8(g_file_info_get_attribute_string(i, "metadata::" + name)));

    /// <summary>Changes a note about a file. Null removes it.</summary>
    public static bool SetNote(string file, string name, string? value)
    {
        if (!Available) return false;
        var f = g_file_new_for_commandline_arg(file); var text = value is null ? IntPtr.Zero : Marshal.StringToCoTaskMemUTF8(value);
        try
        {
            if (g_file_set_attribute(f, "metadata::" + name, value is null ? 0 : 1, text, 0, IntPtr.Zero, out var error) != 0) return true;
            if (error != IntPtr.Zero) g_error_free(error); return false;
        }
        finally { Marshal.FreeCoTaskMem(text); g_object_unref(f); }
    }

    /// <summary>Names of the icon a file has by its type, best first.</summary>
    public static IReadOnlyList<string> IconNames(string file) => Info<IReadOnlyList<string>>(file, "standard::icon", [], i =>
    {
        var icon = g_file_info_get_icon(i); if (icon == IntPtr.Zero) return []; var p = g_icon_to_string(icon); var s = Marshal.PtrToStringUTF8(p) ?? ""; g_free(p);
        return s.StartsWith(". GThemedIcon ", StringComparison.Ordinal) ? s[14..].Split(' ', StringSplitOptions.RemoveEmptyEntries) : [s];
    });
}
