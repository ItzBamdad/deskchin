using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using Deskchin.Core;
using Deskchin.Render;
namespace Deskchin.App;

public sealed class Settings
{
    public string? Language { get; set; }
    public IconLook Theme { get; set; } = IconLook.Glass;
    public HashSet<string> Pinned { get; set; } = [];
    /// <summary>The user's own groups, what they moved by hand, and the order of groups.</summary>
    public Grouping Groups { get; set; } = new();
    /// <summary>True while "Align icons to grid" is off because a shape needed it off.</summary>
    public bool TurnedSnapOff { get; set; }
    /// <summary>How and over which wallpaper the desktop icons were last drawn.</summary>
    public IconLook? DrawnLook { get; set; }
    public string? DrawnOver { get; set; }

    public static string Folder { get; } = Environment.GetEnvironmentVariable("DESKCHIN_DATA") is { Length: > 0 } d ? d : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Deskchin");
    static string FilePath => Path.Combine(Folder, "settings.json");
    static readonly JsonSerializerOptions Json = new() { WriteIndented = true, Converters = { new JsonStringEnumConverter() } };

    public static Settings Load()
    {
        try { return File.Exists(FilePath) ? JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath), Json) ?? new() : new(); }
        catch (Exception e) when (e is JsonException or IOException) { return new(); }
    }
    public void Save() { Directory.CreateDirectory(Folder); File.WriteAllText(FilePath + ".tmp", JsonSerializer.Serialize(this, Json)); File.Move(FilePath + ".tmp", FilePath, true); }
}
