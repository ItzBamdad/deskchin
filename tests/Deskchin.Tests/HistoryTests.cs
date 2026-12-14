using System.IO;
using Deskchin.Core;
namespace Deskchin.Tests;

public sealed class HistoryTests : IDisposable
{
    readonly string _dir = Path.Combine(Path.GetTempPath(), "deskchin-test-" + Guid.NewGuid().ToString("N")); public void Dispose() { if (Directory.Exists(_dir)) Directory.Delete(_dir, true); }
    static Snapshot Snap(int i) => new(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(i), 5, new() { [@"C:\میز\برنامه.lnk"] = new Spot(i, -i) });

    [Fact] public void Last_in_first_out_with_exact_positions()
    {
        var h = new History(_dir); Assert.Null(h.Peek()); Assert.False(h.Any); h.Push(Snap(1)); h.Push(Snap(2));
        Assert.Equal(new Spot(2, -2), h.Peek()!.Spots[@"C:\میز\برنامه.lnk"]); h.Drop(); Assert.Equal(new Spot(1, -1), new History(_dir).Peek()!.Spots[@"C:\میز\برنامه.lnk"]);
    }
    [Fact] public void Damaged_file_is_skipped() { var h = new History(_dir); h.Push(Snap(1)); File.WriteAllText(Path.Combine(_dir, "99999999.json"), "{oops"); Assert.Equal(1, h.Peek()!.Spots.Values.Single().X); }
    [Fact] public void Old_snapshots_are_trimmed() { var h = new History(_dir); for (var i = 0; i < 40; i++) h.Push(Snap(i)); Assert.Equal(30, Directory.GetFiles(_dir).Length); Assert.Equal(39, h.Peek()!.Spots.Values.Single().X); }
}
