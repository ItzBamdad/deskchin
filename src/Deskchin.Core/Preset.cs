using System.Text.Json;
using System.Text.Json.Serialization;
namespace Deskchin.Core;

/// <summary>How icons sit inside an area: packed from its start, centred, spread out evenly, or one line for each group.</summary>
public enum Fill { Centre, Start, Spread, Lines }

/// <summary>
/// A rectangle on one monitor that icons are placed in. Its sides are shares of the monitor's work area,
/// so the same layout works at another resolution. No groups means "everything that has no area of its own".
/// </summary>
public sealed record PresetArea(int Screen, double Left, double Top, double Right, double Bottom)
{
    public List<string> Groups { get; init; } = [];
    public Fill Fill { get; init; }

    public static PresetArea Of(int screen, Grid g, int column, int row, int columns, int rows) => new(screen, (double)column / g.Columns, (double)row / g.Rows, (double)(column + columns) / g.Columns, (double)(row + rows) / g.Rows);

    /// <summary>The cells this area covers on a real monitor. At least one, never outside.</summary>
    public (int Column, int Row, int Columns, int Rows) Cells(Grid g)
    {
        static (int At, int Size) Side(double from, double to, int count) { var a = Math.Clamp((int)Math.Round(from * count), 0, count - 1); return (a, Math.Clamp((int)Math.Round(to * count), a + 1, count) - a); }
        var (c, w) = Side(Left, Right, g.Columns); var (r, h) = Side(Top, Bottom, g.Rows);
        if (Right >= .999) c = g.Columns - w; if (Bottom >= .999) r = g.Rows - h;                 // an area at the far edge stays at that edge
        return (c, r, w, h);
    }
}

/// <summary>A layout the user built.</summary>
public sealed record Preset(string Id, string Name, int Screens, List<PresetArea> Areas);

/// <summary>The user's own layouts, in one file that is never half-written.</summary>
public sealed class PresetStore(string folder)
{
    static readonly JsonSerializerOptions Json = new() { WriteIndented = true, Converters = { new JsonStringEnumConverter() } };
    string FilePath => Path.Combine(folder, "layouts.json"); List<Preset>? _all;

    public IReadOnlyList<Preset> All => _all ??= Load();
    List<Preset> Load()
    {
        if (!File.Exists(FilePath)) return [];
        try { return (JsonSerializer.Deserialize<List<Preset>>(File.ReadAllText(FilePath), Json) ?? []).Where(p => p is { Id: not null, Name: not null, Areas: not null }).ToList(); }
        catch (JsonException) { File.Move(FilePath, FilePath + ".broken", true); return []; }
    }

    /// <summary>Adds a layout, or replaces the one with the same id.</summary>
    public void Save(Preset p) { var all = All.ToList(); var i = all.FindIndex(x => x.Id == p.Id); if (i < 0) all.Add(p); else all[i] = p; Write(all); }
    public void Delete(string id) => Write(All.Where(p => p.Id != id).ToList());
    void Write(List<Preset> all) { Directory.CreateDirectory(folder); File.WriteAllText(FilePath + ".tmp", JsonSerializer.Serialize(all, Json)); File.Move(FilePath + ".tmp", FilePath, true); _all = all; }
}
