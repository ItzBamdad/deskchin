// Runs Deskchin on a real macOS or Linux desktop and checks what the desktop does. It moves every icon and changes
// some, so it only starts on a test machine that says so.
using System.Diagnostics;
using Deskchin.Core;
using Deskchin.Platforms;
using Deskchin.Render;
using Deskchin.Shared;

if (Environment.GetEnvironmentVariable("DESKCHIN_LIVE_CHECK") != "yes") { Console.WriteLine("This moves every icon on the desktop. Set DESKCHIN_LIVE_CHECK=yes on a test machine to run it."); return 2; }
var output = Path.GetFullPath(args.ElementAtOrDefault(0) ?? "out"); var shooter = args.ElementAtOrDefault(1); var restart = args.ElementAtOrDefault(2); Directory.CreateDirectory(output); var failures = 0; var clock = Stopwatch.StartNew();
var (desktop, os) = Platform.Connect(Settings.Folder); Text.On = os; var desk = new Desk(new Settings(), desktop);

void Log(string s) => Console.WriteLine($"[{clock.Elapsed.TotalSeconds,6:0.0}] {s}");
void Check(string what, bool good, string details = "") { Log((good ? "ok    " : "FAIL  ") + what + (good || details.Length == 0 ? "" : ": " + details)); if (!good) failures++; }
void Bash(params string[] what) { using var p = Process.Start(new ProcessStartInfo("bash", what) { UseShellExecute = false }); p!.WaitForExit(60000); }

/// A desktop can say it moved an icon and show something else, so the screenshot has the last word.
void Shot(string name, bool compare = true, IReadOnlyDictionary<string, Picture>? not = null)
{
    Thread.Sleep(2500); desk.Refresh(); Draw(name + "-expected.png"); if (shooter is null) return;
    var file = Path.Combine(output, name + "-real.png"); Bash(shooter, file); if (Images.Load(file) is not { } real) { Check(name + " has a screenshot", false); return; }
    var s = desk.State; var n = s.MainScreen; var b = s.Screens[n].Bounds; var wall = desk.Walls[n]; if (!compare) return;
    if (real.Width < b.Width || real.Height < b.Height) { Check(name + " has a screenshot of the whole monitor", false, $"{real.Width}x{real.Height}"); return; }
    var here = s.Icons.Where(i => s.ScreenOf(i.X, i.Y) == n).ToList(); var missing = here.Where(i => desktop.Artwork(i.Path, s.IconSize) is { } art && !Closer(art, null, i)).ToList();
    Check($"{name}: {here.Count - missing.Count} of {here.Count} seen on the screen", missing.Count == 0, string.Join(", ", missing.Select(i => $"{i.Name} at {i.X},{i.Y}")));
    if (not is not null) { var old = here.Where(i => not.ContainsKey(i.Path) && !Closer(desktop.Artwork(i.Path, s.IconSize)!, not[i.Path], i)).ToList(); Check(name + ": the new pictures are seen on the screen", old.Count == 0, string.Join(", ", old.Select(i => i.Name))); }

    // Whether the screen looks more like this picture than like the other one, or than like the bare wallpaper.
    bool Closer(Picture art, Picture? other, DesktopIcon i)
    {
        long near = 0, far = 0;
        for (var y = 0; y < art.Height; y++) for (var x = 0; x < art.Width; x++)
        {
            int a = (y * art.Width + x) * 4, tx = i.X - b.Left + x, ty = i.Y - b.Top + y; if (art.Bgra[a + 3] < 128 || tx < 0 || ty < 0 || tx >= b.Width || ty >= b.Height) continue; int t = (ty * wall.Width + tx) * 4, r = (ty * real.Width + tx) * 4;
            for (var c = 0; c < 3; c++) { int Over(Picture p) => (p.Bgra[a + c] * p.Bgra[a + 3] + wall.Bgra[t + c] * (255 - p.Bgra[a + 3])) / 255; near += Math.Abs(real.Bgra[r + c] - Over(art)); far += Math.Abs(real.Bgra[r + c] - (other is null ? wall.Bgra[t + c] : Over(other))); }
        }
        return near < far;
    }
}

// What Deskchin believes the main monitor looks like, to hold next to the real screenshot.
void Draw(string file)
{
    var s = desk.State; var n = s.MainScreen; var b = s.Screens[n].Bounds; var wall = desk.Walls[n]; var px = wall.Bgra.ToArray();
    foreach (var i in s.Icons.Where(i => s.ScreenOf(i.X, i.Y) == n)) if (desktop.Artwork(i.Path, s.IconSize) is { } art)
        for (var y = 0; y < art.Height; y++) for (var x = 0; x < art.Width; x++)
        {
            int tx = i.X - b.Left + x, ty = i.Y - b.Top + y; if (tx < 0 || ty < 0 || tx >= wall.Width || ty >= wall.Height) continue; int a = (y * art.Width + x) * 4, t = (ty * wall.Width + tx) * 4; var alpha = art.Bgra[a + 3];
            for (var c = 0; c < 3; c++) px[t + c] = (byte)((art.Bgra[a + c] * alpha + px[t + c] * (255 - alpha)) / 255);
        }
    Images.SavePng(new(wall.Width, wall.Height, px), Path.Combine(output, file));
}

bool Same(string one, string two)
{
    if (Images.Load(Path.Combine(output, one)) is not { } a || Images.Load(Path.Combine(output, two)) is not { } b || a.Width != b.Width || a.Height != b.Height) return false; var different = 0;
    for (var y = 40; y < a.Height - 120; y++) for (var x = 0; x < a.Width; x++) { var at = (y * a.Width + x) * 4; if (Enumerable.Range(at, 3).Any(k => Math.Abs(a.Bgra[k] - b.Bgra[k]) > 60)) different++; }
    return different < a.Width * a.Height / 500;                                                    // the piles Finder draws are a little untidy
}

string Describe(DesktopIcon i) => $"{i.Name} [{i.Kind}, {i.Category}] {i.X},{i.Y}" + (i.Target is { } t ? " -> " + t : "");

// A plan is kept when every icon is at its place. Finder may be a point off; Linux desktops have cells.
void Compare(string what, IReadOnlyDictionary<string, Spot> want)
{
    var now = Desk.Places(desk.State.Icons); var off = want.Where(p => !now.TryGetValue(p.Key, out var s) || Math.Abs(s.X - p.Value.X) > 2 || Math.Abs(s.Y - p.Value.Y) > 2).ToList();
    Check($"{what}: {want.Count - off.Count} of {want.Count} in place", off.Count == 0, string.Join("; ", off.Take(6).Select(p => $"{Path.GetFileName(p.Key)} wanted {p.Value} is {now.GetValueOrDefault(p.Key)}")));
}

try
{
    desk.Refresh(); var state = desk.State; Log($"{os}: {state.Icons.Count} icons of {state.IconSize}, flags {state.Flags:x}, scale {state.Scale}, fixed grid {state.FixedGrid}");
    foreach (var s in state.Screens) Log($"screen {s}"); foreach (var i in state.Icons) Log("  " + Describe(i));
    Check("has icons", state.Icons.Count > 0); Check("every icon has a picture", state.Icons.All(i => desk.Image(i.Id) is not null), string.Join(", ", state.Icons.Where(i => desk.Image(i.Id) is null).Select(i => i.Name)));
    Check("wallpaper fits the monitor", desk.Walls.Zip(state.Screens).All(p => p.First.Width == p.Second.Bounds.Width && p.First.Height == p.Second.Bounds.Height)); 
    // With stacks or sorting on, Finder keeps its own places and reports others.
    bool Own(uint f) => os == Os.Mac && (f & DesktopState.AutoArrangeFlag) != 0; Shot("1-before", !Own(state.Flags)); var steps = new Stack<(string Name, Dictionary<string, Spot> Places, uint Flags)>(); void Step(string name) => steps.Push((name, Desk.Places(desk.State.Icons), desk.State.Flags));


    var flags = state.Flags; Step("the start");
    foreach (var (kind, n) in new[] { (LayoutKind.ThreeSides, 2), (LayoutKind.Circle, 3), (LayoutKind.Groups, 4) })
    {
        var choice = new Choice(kind, null); var plan = desk.Plan(choice, Stage.Of(desk.State, 1)); var r = await desk.Arrange(choice, 1, null); Log($"{kind}: {Text.Done(r.Moved, r.Stuck)}"); Check($"{kind} left nobody behind", r.Stuck == 0); Compare(kind.ToString(), plan); Shot($"{n}-{kind}"); Step(kind.ToString());
    }
    if (restart is not null) { var places = Desk.Places(desk.State.Icons); Bash(restart); desk.Refresh(); Compare("after the desktop started again", places); Shot("4-started-again"); }
    if (state.Screens.Count > 1) { var choice = new Choice(LayoutKind.WideThreeSides, null); var plan = desk.Plan(choice, Stage.Of(desk.State, 2)); var r = await desk.Arrange(choice, 2, null); Compare("two monitors", plan); Check("nobody left behind", r.Stuck == 0); Shot("5-two-monitors"); Step("two monitors"); }

    var can = desk.State.Icons.Where(desktop.Icons.CanChange).ToList(); Log("can redraw: " + string.Join(", ", can.Select(i => i.Name))); Check("some icons can be redrawn", can.Count > 0);
    var bytes = can.ToDictionary(i => i.Path, i => File.ReadAllBytes(i.Path)); var pictures = can.ToDictionary(i => i.Path, i => desktop.Artwork(i.Path, 64)!.Bgra);
    var drawn = await desk.Draw(IconLook.Glass); Check($"redrew {drawn.Done}", drawn.Done == can.Count); Check("the desktop has the new pictures", can.All(i => !desktop.Artwork(i.Path, 64)!.Bgra.SequenceEqual(pictures[i.Path]))); Shot("6-glass", true, can.ToDictionary(i => i.Path, i => desktop.Icons.Original(i.Path)!.Resize(desk.State.IconSize, desk.State.IconSize)));
    var undone = desktop.Icons.Restore(); Check($"put {undone.Done} icons back", undone.Done == can.Count && undone.Skipped == 0 && !desktop.Icons.Any);
    Check("the files are the same as before", can.All(i => File.ReadAllBytes(i.Path).SequenceEqual(bytes[i.Path]))); Check("the pictures are the same as before", can.All(i => desktop.Artwork(i.Path, 64)!.Bgra.SequenceEqual(pictures[i.Path])));

    steps.Pop(); while (desk.CanPutBack) { var r = await desk.PutBack(); var (name, places, f) = steps.Pop(); if (!Own(f)) Compare("put back to " + name, places); Log($"put back {r.Moved}, stuck {r.Stuck}"); } Check("the desktop's settings are back", desk.State.Flags == flags, $"{desk.State.Flags:x} instead of {flags:x}"); Shot("7-put-back", !Own(flags)); if (Own(flags)) Check("the screen looks the same as at the start", shooter is null || Same("1-before-real.png", "7-put-back-real.png"));
}
catch (Exception e) { Log("FAIL  " + e); if (e is DesktopException d) Log(Text.NoDesktop(d.Why)); failures++; }
Log(failures == 0 ? "everything worked" : $"{failures} failed"); return failures == 0 ? 0 : 1;
