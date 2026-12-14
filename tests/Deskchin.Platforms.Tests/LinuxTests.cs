using Deskchin.Core;
using Deskchin.Platforms.Linux;
using Deskchin.Shared;
namespace Deskchin.Platforms.Tests;

public class LinuxTests
{
    // What the extension answered on Ubuntu 24.04, with a second monitor added on the right.
    const string Geometry = "((true, '', [<[<{'x': <0.0>, 'y': <0.0>, 'width': <1920.0>, 'height': <1080.0>, 'scaleFactor': <1.0>, 'marginTop': <32.0>, 'marginBottom': <0.0>, 'marginLeft': <66.0>, 'marginRight': <0.0>, 'monitorIndex': <0.0>, 'primaryMonitor': <0.0>}>, <{'x': <1920.0>, 'y': <0.0>, 'width': <1280.0>, 'height': <1024.0>, 'scaleFactor': <1.0>, 'marginTop': <0.0>, 'marginBottom': <0.0>, 'marginLeft': <0.0>, 'marginRight': <0.0>, 'monitorIndex': <1.0>, 'primaryMonitor': <0.0>}>]>]),)";

    [Fact] public void Reads_the_monitors_the_extension_reports()
    {
        var all = GnomeDesktop.Monitors(Geometry); Assert.Equal(2, all.Count); Assert.Equal([true, false], all.Select(m => m.Main)); Assert.Equal(new Area(66, 32, 1854, 1048), all[0].Work); Assert.Equal(new Area(1920, 0, 1280, 1024), all[1].Work);
        var g = all[0].Screen("standard").Grid; Assert.Equal((14, 9), (g.Columns, g.Rows));
    }

    [Fact] public void Reads_the_answer_of_a_real_desktop()
    {
        // Word for word from Ubuntu 26.04.
        const string real = "((true, signature 'av', [<[<{'x': 0.0, 'y': 0.0, 'width': 1920.0, 'height': 1080.0, 'scaleFactor': 1.0, 'marginTop': 32.0, 'marginBottom': 0.0, 'marginLeft': 66.0, 'marginRight': 0.0, 'monitorIndex': 0.0, 'primaryMonitor': 0.0}>, <{'x': 1920.0, 'y': 0.0, 'width': 1600.0, 'height': 900.0, 'scaleFactor': 1.0, 'marginTop': 0.0, 'marginBottom': 0.0, 'marginLeft': 0.0, 'marginRight': 0.0, 'monitorIndex': 1.0, 'primaryMonitor': 0.0}>]>]),)";
        var all = GnomeDesktop.Monitors(real); Assert.Equal(2, all.Count); Assert.Equal(new Area(66, 32, 1854, 1048), all[0].Work); Assert.Equal(new Area(1920, 0, 1600, 900), all[1].Work); Assert.Equal([true, false], all.Select(m => m.Main));
    }

    [Fact] public void Finds_the_dock_on_the_side_the_older_extension_puts_it()
    {
        // Persian Ubuntu 24.04 reported the 66 pixels on the right, where the dock is, but started its icons 66 pixels from the left.
        var persian = Geometry.Replace("'marginLeft': <66.0>, 'marginRight': <0.0>", "'marginLeft': <0.0>, 'marginRight': <66.0>");
        var m = GnomeDesktop.Monitors(persian, true)[0]; Assert.Equal(new Area(66, 32, 1854, 1048), m.Work); var g = m.Screen("standard").Grid; Assert.Equal((66, 13), (g.Left, g.Columns));            // the 14th is under the dock
        for (var c = 0; c < g.Columns; c++) Assert.Equal((c, 2), m.CellAt(m.Corner(c, 2, "standard"), "standard")); Assert.Equal((12, 2), m.CellAt(new(1800, 300), "standard"));
        var left = GnomeDesktop.Monitors(Geometry, true)[0]; g = left.Screen("standard").Grid; Assert.Equal((132, 13), (g.Left, g.Columns)); Assert.Equal((0, 0), left.CellAt(left.Corner(0, 0, "standard"), "standard")); Assert.True(left.Corner(0, 0, "standard").X >= 66);
        Assert.Equal(new Area(0, 32, 1854, 1048), GnomeDesktop.Monitors(persian)[0].Work);
    }

    [Fact] public void Saves_the_same_positions_the_extension_saves()
    {
        // Seen on a real Ubuntu desktop: 68,34 / 68,150 / 68,266 / 68,383 / 68,499 / 68,616.
        var m = GnomeDesktop.Monitors(Geometry)[0]; Assert.Equal([34, 150, 266, 383, 499, 616], Enumerable.Range(0, 6).Select(r => m.Corner(0, r, "standard").Y)); Assert.Equal(68, m.Corner(0, 0, "standard").X);
    }

    [Theory] [InlineData("tiny")] [InlineData("small")] [InlineData("standard")] [InlineData("large")]
    public void Every_cell_comes_back_as_itself(string size)
    {
        foreach (var m in GnomeDesktop.Monitors(Geometry)) { var g = m.Screen(size).Grid; for (var c = 0; c < g.Columns; c++) for (var r = 0; r < g.Rows; r++) { Assert.Equal((c, r), m.CellAt(m.Corner(c, r, size), size)); Assert.Equal((c, r), g.CellOf(g.At(c, r))); } }
    }

    static KdeDesktop.View Kde(int width = 1920, int height = 1080, string positions = "", int arrangement = 0, int alignment = 0) => new(1, "org.kde.plasma.folder", 0, 0, 0, width, height, positions, -1, arrangement, alignment, 3, 1, 2, "desktop:/", "", 2, "");
    static KdeDesktop.Plasma Plasma(string version, int unit, int panel, bool floating) => new(version, unit, [], [new(0, "bottom", panel, "none", floating)]);

    [Fact] public void Has_the_same_cells_as_plasma()
    {
        // Measured on screenshots of real desktops: 16 x 120 wide on Plasma 5.27, 17 x 112 wide and 114 high on 6.6.
        var old = KdeDesktop.Measure(Plasma("5.27.12", 20, 50, false), Kde()).Grid; Assert.Equal((16, 8, 120, 128), (old.Columns, old.Rows, old.CellWidth, old.CellHeight));
        var now = KdeDesktop.Measure(Plasma("6.6.7", 18, 46, true), Kde()).Grid; Assert.Equal((17, 9, 112, 114), (now.Columns, now.Rows, now.CellWidth, now.CellHeight));
    }

    [Theory] [InlineData(0, 0)] [InlineData(0, 1)] [InlineData(1, 0)] [InlineData(1, 1)]
    public void Plasma_positions_survive_a_round_trip(int arrangement, int alignment)
    {
        var d = Kde(positions: """{"1280x720":["5","11","desktop:/old.txt","0","3"]}""", arrangement: arrangement, alignment: alignment); var g = KdeDesktop.Measure(Plasma("6.6.7", 18, 46, true), d).Grid;
        var text = KdeDesktop.Compose(d, g, false, [("a, b.csv", 4, 2), ("گزارش 100%.txt", 16, 8)]); var back = KdeDesktop.Places(d with { Positions = text });
        Assert.Equal(arrangement == 0 ? 17 : 9, back.Line); Assert.Equal(["a, b.csv", "گزارش 100%.txt"], back.Cells.Keys.Order(StringComparer.Ordinal)); Assert.Contains("\"1280x720\":[\"5\",\"11\",\"desktop:/old.txt\",\"0\",\"3\"]", text);
        var column = alignment == 1 ? 12 : 4; Assert.Equal(arrangement == 0 ? (2, column) : (column, 2), back.Cells["a, b.csv"]);
    }

    [Theory]
    [InlineData("fa_IR.UTF-8", null, "fa", true)] [InlineData("fa_IR.UTF-8", "fa:en", "fa", true)] [InlineData("fa_IR.UTF-8", null, "", false)]     // KDE stays as it is when Qt does not speak Persian
    [InlineData("en_US.UTF-8", null, "fa", false)] [InlineData("fa_IR.UTF-8", "en_US:fa", "fa", false)] [InlineData("en_US.UTF-8", "fa", "fa", true)] [InlineData("de_DE.UTF-8", null, "de", false)] [InlineData("C.UTF-8", null, "fa", false)] [InlineData(null, null, "fa", false)]
    public void Knows_when_plasma_is_turned_around(string? lang, string? language, string has, bool turned) => Assert.Equal(turned, KdeDesktop.RightToLeft(v => v switch { "LANG" => lang, "LANGUAGE" => language, _ => null }, l => l == has));

    [Theory] [InlineData(0, true)] [InlineData(1, false)]
    public void A_turned_around_plasma_counts_from_the_other_side(int alignment, bool right)
    {
        var d = Kde(alignment: alignment) with { Mirrored = true }; var g = KdeDesktop.Measure(Plasma("6.6.7", 18, 46, true), d).Grid;
        Assert.Equal((0, right ? 16 : 0), KdeDesktop.Places(d with { Positions = KdeDesktop.Compose(d, g, false, [("a.txt", 0, 0)]) }).Cells["a.txt"]);
        Assert.Equal(right ? 1920 : 17 * 112, g.Left + g.Width);                                                                              // the last cell touches the right edge
    }

    [Fact] public void Predicts_the_order_plasma_starts_with()
    {
        DesktopIcon I(string name, IconKind kind = IconKind.File) => new(name, name, name, kind, 0, 0);
        DesktopIcon[] all = [I("a, b.csv"), I("Files"), I("budget.xlsx"), I("100%.md"), I("Work", IconKind.Folder)];
        Assert.Equal(["Work", "100%.md", "Files", "a, b.csv", "budget.xlsx"], KdeDesktop.Order(all, System.Globalization.CultureInfo.InvariantCulture).Select(i => i.Name));   // seen on a machine without a language
        Assert.Equal(["Work", "100%.md", "a, b.csv", "budget.xlsx", "Files"], KdeDesktop.Order(all, new("en-US")).Select(i => i.Name));
    }

    [Fact] public void Reads_the_older_plain_list() => Assert.Equal((4, 8), KdeDesktop.Places(Kde(positions: @"9,17,desktop:/notes.txt,4,8,desktop:/a\\, b.csv,0,1")).Cells["notes.txt"]);

    [Theory]
    [InlineData("env GDK_BACKEND=x11 /usr/bin/firefox %u", "/usr/bin/firefox")]
    [InlineData("/usr/bin/flatpak run --branch=stable --arch=x86_64 com.spotify.Client @@u %U @@", "Client")]
    [InlineData("\"/opt/My App/app\" --x", "/opt/My App/app")]
    [InlineData("steam steam://rungameid/620", "steam://rungameid/620")]
    [InlineData("env BAMF_DESKTOP_FILE_HINT=/x.desktop /snap/bin/code %F", "/snap/bin/code")]
    public void Finds_the_program_behind_a_launcher(string exec, string program) => Assert.Equal(program, DesktopFolder.Program(exec));

    [Fact] public void Changing_the_icon_line_leaves_the_rest_of_a_launcher_alone()
    {
        const string text = "# mine\n[Desktop Entry]\nName=Files\nIcon=system-file-manager\nExec=dolphin\n\n[Desktop Action new]\nIcon=other\n";
        var changed = KeyFile.With(text, "Desktop Entry", "Icon", "/a b.png"); Assert.Equal(text.Replace("system-file-manager", "/a b.png"), changed); Assert.Equal(text, KeyFile.With(changed, "Desktop Entry", "Icon", "system-file-manager"));
        const string bare = "[Desktop Entry]\r\nName=X\r\n"; Assert.Equal(bare, KeyFile.With(KeyFile.With(bare, "Desktop Entry", "Icon", "y"), "Desktop Entry", "Icon", null));
    }

    [Theory] [InlineData("'Yaru-dark'", "Yaru-dark")] [InlineData("\"it's\"", "it's")] [InlineData("true", "true")] [InlineData("''", "")]
    public void Unquotes_settings(string raw, string value) => Assert.Equal(value, GnomeDesktop.Unquote(raw));

    // What Plasma itself saved for these names on real desktops.
    [Theory] [InlineData("<>\"{}|^\\`[]%25&+=;:@~ $!()*.txt", "%3C%3E%22%7B%7D%7C%5E%5C%60[]%2525&+=;:@~ $!()*.txt", true)] [InlineData("<>\"{}|^\\`[]%25&+=;:@~ $!()*.txt", "%3C%3E%22%7B%7D%7C%5E%5C%60%5B%5D%2525&+=;:@~ $!()*.txt", false)]
    [InlineData("100% #2?.md", "100%25 %232%3F.md", true)] [InlineData("it's \"quoted\".txt", "it's %22quoted%22.txt", false)] [InlineData("گزارش.txt", "گزارش.txt", false)]
    public void Spells_names_like_plasma(string name, string saved, bool old) => Assert.Equal("desktop:/" + saved, KdeDesktop.UrlOf(name, old));

    [Fact] public void Reads_the_odd_commas_of_plasma_5()
    {
        var cells = KdeDesktop.Places(Kde(positions: """{"1920x1080":["8"\,"16"\,"desktop:/Work"\,"0"\,"15"\,"desktop:/back%5Cslash.txt"\,"2"\,"4"\,"desktop:/a\, b.csv"\,"2"\,"6"]}"""));
        Assert.Equal(16, cells.Line); Assert.Equal((0, 15), cells.Cells["Work"]); Assert.Equal((2, 4), cells.Cells["back\\slash.txt"]); Assert.Equal((2, 6), cells.Cells["a, b.csv"]);
    }
}
