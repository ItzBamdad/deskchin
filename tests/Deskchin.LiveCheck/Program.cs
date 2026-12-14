// Runs Deskchin on a real macOS or Linux desktop and checks what the desktop does. It moves every icon and changes
// some, so it only starts on a test machine that says so.
using System.Diagnostics;
using Deskchin.Core;
using Deskchin.Platforms;
using Deskchin.Render;
using Deskchin.Shared;

if (Environment.GetEnvironmentVariable("DESKCHIN_LIVE_CHECK") != "yes") { Console.WriteLine("This moves every icon on the desktop. Set DESKCHIN_LIVE_CHECK=yes on a test machine to run it."); return 2; }
var output = Path.GetFullPath(args.ElementAtOrDefault(0) ?? "out"); var shooter = args.ElementAtOrDefault(1); Directory.CreateDirectory(output); var failures = 0; var clock = Stopwatch.StartNew();
var (desktop, os) = Platform.Connect(Settings.Folder); Text.On = os; var desk = new Desk(new Settings(), desktop);

void Log(string s) => Console.WriteLine($"[{clock.Elapsed.TotalSeconds,6:0.0}] {s}");
void Check(string what, bool good, string details = "") { Log((good ? "ok    " : "FAIL  ") + what + (good || details.Length == 0 ? "" : ": " + details)); if (!good) failures++; }
void Shot(string name)
{
    Thread.Sleep(2500); Draw(name + "-expected.png"); if (shooter is null) return;
    using var p = Process.Start(new ProcessStartInfo("bash", [shooter, Path.Combine(output, name + "-real.png")]) { UseShellExecute = false }); p!.WaitForExit(20000);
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
    Check("wallpaper fits the monitor", desk.Walls.Zip(state.Screens).All(p => p.First.Width == p.Second.Bounds.Width && p.First.Height == p.Second.Bounds.Height)); Shot("1-before");

    var before = Desk.Places(state.Icons); var flags = state.Flags;
    foreach (var (kind, n) in new[] { (LayoutKind.ThreeSides, 2), (LayoutKind.Circle, 3), (LayoutKind.Groups, 4) })
    {
        var choice = new Choice(kind, null); var plan = desk.Plan(choice, Stage.Of(desk.State, 1)); var r = await desk.Arrange(choice, 1, null); Log($"{kind}: {Text.Done(r.Moved, r.Stuck)}"); Check($"{kind} left nobody behind", r.Stuck == 0); Compare(kind.ToString(), plan); Shot($"{n}-{kind}");
    }
    if (state.Screens.Count > 1) { var choice = new Choice(LayoutKind.WideThreeSides, null); var plan = desk.Plan(choice, Stage.Of(desk.State, 2)); var r = await desk.Arrange(choice, 2, null); Compare("two monitors", plan); Check("nobody left behind", r.Stuck == 0); Shot("5-two-monitors"); }

    var can = desk.State.Icons.Where(desktop.Icons.CanChange).ToList(); Log("can redraw: " + string.Join(", ", can.Select(i => i.Name))); Check("some icons can be redrawn", can.Count > 0);
    var bytes = can.ToDictionary(i => i.Path, i => File.ReadAllBytes(i.Path)); var pictures = can.ToDictionary(i => i.Path, i => desktop.Artwork(i.Path, 64)!.Bgra);
    var drawn = await desk.Draw(IconLook.Glass); Check($"redrew {drawn.Done}", drawn.Done == can.Count); Check("the desktop has the new pictures", can.All(i => !desktop.Artwork(i.Path, 64)!.Bgra.SequenceEqual(pictures[i.Path]))); Shot("6-glass");
    var undone = desktop.Icons.Restore(); Check($"put {undone.Done} icons back", undone.Done == can.Count && undone.Skipped == 0 && !desktop.Icons.Any);
    Check("the files are the same as before", can.All(i => File.ReadAllBytes(i.Path).SequenceEqual(bytes[i.Path]))); Check("the pictures are the same as before", can.All(i => desktop.Artwork(i.Path, 64)!.Bgra.SequenceEqual(pictures[i.Path])));

    while (desk.CanPutBack) await desk.PutBack(); Compare("put back", before); Check("the desktop's settings are back", desk.State.Flags == flags, $"{desk.State.Flags:x} instead of {flags:x}"); Shot("7-put-back");
}
catch (Exception e) { Log("FAIL  " + e); if (e is DesktopException d) Log(Text.NoDesktop(d.Why)); failures++; }
Log(failures == 0 ? "everything worked" : $"{failures} failed"); return failures == 0 ? 0 : 1;
