using System.Text.Json;
namespace Deskchin.Core;

/// <summary>Everything needed to put the desktop back the way it was.</summary>
public sealed record Snapshot(DateTime When, uint ViewFlags, Dictionary<string, Spot> Spots)
{
    /// <summary>True when Deskchin also changed how the icons look right after this snapshot.</summary>
    public bool LooksChanged { get; init; }
}

/// <summary>Saved arrangements, newest last. Written to disk before anything on the desktop moves.</summary>
public sealed class History(string folder)
{
    const int Keep = 30;
    string[] Files => Directory.Exists(folder) ? Directory.GetFiles(folder, "*.json").Order(StringComparer.Ordinal).ToArray() : [];
    public bool Any => Files.Length > 0;

    public void Push(Snapshot s)
    {
        Directory.CreateDirectory(folder); var name = s.When.ToUniversalTime().ToString("yyyyMMdd-HHmmss-fffffff");
        Write(Path.Combine(folder, name + ".json"), s);
        foreach (var old in Files.SkipLast(Keep)) File.Delete(old);
    }

    public void ReplaceLast(Snapshot s) { if (Files.LastOrDefault() is { } f) Write(f, s); }

    public Snapshot? Peek()
    {
        foreach (var f in Files.Reverse())
            try { return JsonSerializer.Deserialize<Snapshot>(File.ReadAllText(f), Json); } catch (JsonException) { File.Move(f, f + ".broken", true); }
        return null;
    }

    public void Drop() { if (Files.LastOrDefault() is { } f) File.Delete(f); }

    static void Write(string path, Snapshot s) { File.WriteAllText(path + ".tmp", JsonSerializer.Serialize(s, Json)); File.Move(path + ".tmp", path, true); }
    static readonly JsonSerializerOptions Json = new() { WriteIndented = true };
}
