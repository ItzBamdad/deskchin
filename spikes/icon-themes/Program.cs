// READ-ONLY spike: lists desktop icons with positions and exports their artwork. "lnktest" only touches files in the folder it is given.
using System.Runtime.InteropServices; using System.Text; using System.Text.Json;
static class P {
  [STAThread] static int Main(string[] a) {
    SetProcessDpiAwarenessContext(new IntPtr(-4));
    if (a[0]=="one") { Shot(a[1],a[2]); return 0; }
    if (a[0]=="lnktest") return LnkTest(a[1], a[2]);
    var sw=(IShellWindows)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("9BA05972-F6A8-11CF-A442-00A0C90A8F39")));
    object loc=0, root=null; Marshal.ThrowExceptionForHR(sw.FindWindowSW(ref loc, ref root, 8, out int hwnd, 1, out object disp));
    var sp=(IServiceProvider_)disp; var sid=new Guid("4C96BE40-915C-11CF-99D3-00AA004AE837"); var iid=typeof(IShellBrowser).GUID;
    Marshal.ThrowExceptionForHR(sp.QueryService(ref sid, ref iid, out object sb)); Marshal.ThrowExceptionForHR(((IShellBrowser)sb).QueryActiveShellView(out object sv));
    var fv=(IFolderView2)sv; fv.ItemCount(2,out int n); fv.GetSpacing(out POINT spc); fv.GetCurrentFolderFlags(out uint fl);
    var fid=new Guid("000214E6-0000-0000-C000-000000000046"); fv.GetFolder(ref fid,out object folder);
    var list=new List<object>();
    for(int i=0;i<n;i++){ fv.Item(i,out IntPtr pidl); fv.GetItemPosition(pidl,out POINT pt); var ii=typeof(IShellItem).GUID;
      Marshal.ThrowExceptionForHR(SHCreateItemWithParent(IntPtr.Zero,folder,pidl,ref ii,out object o)); var it=(IShellItem)o;
      string nm=Name(it,0), path=Name(it,0x80028000); Export(o,256,Path.Combine(a[1],$"{i}.raw"),out int w,out int h);
      list.Add(new{i,name=nm,path,x=pt.x,y=pt.y,w,h}); Marshal.FreeCoTaskMem(pidl); }
    File.WriteAllText(Path.Combine(a[1],"icons.json"),JsonSerializer.Serialize(new{count=n,spacing=new[]{spc.x,spc.y},flags=fl,autoArrange=(fl&1)!=0,snapToGrid=(fl&4)!=0,items=list},new JsonSerializerOptions{WriteIndented=true}));
    Console.WriteLine($"items={n} spacing={spc.x}x{spc.y} flags=0x{fl:X} autoArrange={(fl&1)!=0} snapToGrid={(fl&4)!=0}"); return 0; }
  static string Name(IShellItem i,uint k){ return i.GetDisplayName(k,out IntPtr p)==0?Take(p):""; } static string Take(IntPtr p){ var s=Marshal.PtrToStringUni(p); Marshal.FreeCoTaskMem(p); return s; }
  static void Export(object item,int size,string file,out int w,out int h){ var f=(IShellItemImageFactory)item; Marshal.ThrowExceptionForHR(f.GetImage(new SIZE{cx=size,cy=size},4,out IntPtr hb));
    GetObject(hb,Marshal.SizeOf<BITMAP>(),out BITMAP bm); w=bm.w; h=bm.h; var bi=new BITMAPINFO{size=40,w=w,h=-h,planes=1,bpp=32}; var buf=new byte[w*h*4]; var dc=GetDC(IntPtr.Zero); GetDIBits(dc,hb,0,(uint)h,buf,ref bi,0); ReleaseDC(IntPtr.Zero,dc); DeleteObject(hb); File.WriteAllBytes(file,buf); }
  static int LnkTest(string dir,string ico){ // make a shortcut, point it at our icon, ask the shell what it now draws, then undo
    dynamic sh=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")); var p=Path.Combine(dir,"test.lnk"); dynamic l=sh.CreateShortcut(p); l.TargetPath=@"C:\Windows\System32\notepad.exe"; l.Save(); Shot(p,Path.Combine(dir,"lnk-before.raw"));
    string old=l.IconLocation; l.IconLocation=ico+",0"; l.Save(); SHChangeNotify(0x2000,5,Marshal.StringToHGlobalUni(p),IntPtr.Zero); Shot(p,Path.Combine(dir,"lnk-after.raw"));
    l.IconLocation=old; l.Save(); SHChangeNotify(0x2000,5,Marshal.StringToHGlobalUni(p),IntPtr.Zero); Shot(p,Path.Combine(dir,"lnk-restored.raw")); Console.WriteLine("old='"+old+"'"); return 0; }
  static void Shot(string p,string f){ var g=typeof(IShellItem).GUID; Marshal.ThrowExceptionForHR(SHCreateItemFromParsingName(p,IntPtr.Zero,ref g,out object o)); Export(o,256,f,out _,out _); }
  [DllImport("user32")] static extern bool SetProcessDpiAwarenessContext(IntPtr v); [DllImport("user32")] static extern IntPtr GetDC(IntPtr h); [DllImport("user32")] static extern int ReleaseDC(IntPtr h,IntPtr d);
  [DllImport("gdi32",EntryPoint="GetObjectW")] static extern int GetObject(IntPtr h,int c,out BITMAP b); [DllImport("gdi32")] static extern bool DeleteObject(IntPtr h); [DllImport("gdi32")] static extern int GetDIBits(IntPtr dc,IntPtr b,uint s,uint l,byte[] bits,ref BITMAPINFO bi,uint u);
  [DllImport("shell32")] static extern int SHCreateItemWithParent(IntPtr pp,[MarshalAs(UnmanagedType.IUnknown)]object sf,IntPtr pidl,ref Guid r,[MarshalAs(UnmanagedType.IUnknown)]out object o);
  [DllImport("shell32",CharSet=CharSet.Unicode)] static extern int SHCreateItemFromParsingName(string p,IntPtr b,ref Guid r,[MarshalAs(UnmanagedType.IUnknown)]out object o); [DllImport("shell32")] static extern void SHChangeNotify(int e,uint f,IntPtr a,IntPtr b);
}
[StructLayout(LayoutKind.Sequential)] struct POINT{public int x,y;} [StructLayout(LayoutKind.Sequential)] struct SIZE{public int cx,cy;}
[StructLayout(LayoutKind.Sequential)] struct BITMAP{public int t,w,h,wb;public ushort p,bpp;public IntPtr bits;} [StructLayout(LayoutKind.Sequential)] struct BITMAPINFO{public int size,w,h;public short planes,bpp;public int c,si,x,y,u,i;public int pal;}
[ComImport,Guid("85CB6900-4D95-11CF-960C-0080C7F4EE85"),InterfaceType(ComInterfaceType.InterfaceIsDual)] interface IShellWindows{ void a();void b();void c();void d();void e();void f();void g();void h(); [PreserveSig]int FindWindowSW(ref object loc,ref object root,int cls,out int hwnd,int opt,[MarshalAs(UnmanagedType.IDispatch)]out object d); }
[ComImport,Guid("6D5140C1-7436-11CE-8034-00AA006009FA"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IServiceProvider_{ [PreserveSig]int QueryService(ref Guid s,ref Guid r,[MarshalAs(UnmanagedType.IUnknown)]out object o); }
[ComImport,Guid("000214E2-0000-0000-C000-000000000046"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IShellBrowser{ void a();void b();void c();void d();void e();void f();void g();void h();void i();void j();void k();void l(); [PreserveSig]int QueryActiveShellView([MarshalAs(UnmanagedType.IUnknown)]out object v); }
[ComImport,Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IShellItem{ void a();void b(); [PreserveSig]int GetDisplayName(uint k,out IntPtr n); }
[ComImport,Guid("BCC18B79-BA16-442F-80C4-8A59C30C463B"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IShellItemImageFactory{ [PreserveSig]int GetImage(SIZE s,int f,out IntPtr h); }
[ComImport,Guid("1AF3A467-214F-4298-908E-06B03E0B39F9"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IFolderView2{ void a();void b(); [PreserveSig]int GetFolder(ref Guid r,[MarshalAs(UnmanagedType.IUnknown)]out object o); [PreserveSig]int Item(int i,out IntPtr p); [PreserveSig]int ItemCount(uint f,out int n); void c();void d();void e(); [PreserveSig]int GetItemPosition(IntPtr p,out POINT q); [PreserveSig]int GetSpacing(out POINT q);void f();[PreserveSig]int GetAutoArrange();void g();void h(); void i();void j();void k();void l();void m();void n();void o();void p(); [PreserveSig]int GetCurrentFolderFlags(out uint f); }
