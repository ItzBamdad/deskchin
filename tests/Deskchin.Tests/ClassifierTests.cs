using Deskchin.Core;
namespace Deskchin.Tests;

public class ClassifierTests
{
    static Category Of(string name, string? target = null, IconKind kind = IconKind.Shortcut, string? path = null) => Classifier.Classify(new DesktopIcon("x", name, path ?? name + ".lnk", kind, 0, 0, target));

    [Theory]
    [InlineData("Google Chrome", @"C:\Program Files\Google\Chrome\Application\chrome.exe", Category.Browser)]
    [InlineData("Work - Chrome", @"C:\Program Files\Google\Chrome\Application\chrome.exe", Category.Browser)]
    [InlineData("Microsoft Edge", @"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe", Category.Browser)]
    [InlineData("Telegram", null, Category.Chat)]
    [InlineData("WhatsApp", "", Category.Chat)]
    [InlineData("Claude", "", Category.Ai)]
    [InlineData("Spotify", @"C:\Users\me\AppData\Roaming\Spotify\Spotify.exe", Category.Media)]
    [InlineData("VLC media player", @"C:\Program Files\VideoLAN\VLC\vlc.exe", Category.Media)]
    [InlineData("HomeTV", @"C:\Program Files\HomeTVClient\HomeTVClient.exe", Category.Media)]
    [InlineData("AB Download Manager", "", Category.Tools)]
    [InlineData("PowerToys (Preview)", "", Category.Tools)]
    [InlineData("v2rayN", @"D:\v2rayN\v2rayN.exe", Category.Tools)]
    [InlineData("Visual Studio Code", @"C:\Code\Code.exe", Category.Development)]
    [InlineData("Word", @"C:\Program Files\Microsoft Office\root\Office16\WINWORD.EXE", Category.Office)]
    [InlineData("Hades", "steam://rungameid/1145360", Category.Games)]
    [InlineData("Hades II", @"D:\SteamLibrary\steamapps\common\Hades II\Ship\Hades2.exe", Category.Games)]
    [InlineData("Budget", @"C:\Users\me\Documents\budget.xlsx", Category.Documents)]
    [InlineData("AutoCAD 2026", @"C:\Program Files\Autodesk\AutoCAD 2026\acad.exe", Category.Engineering)]
    [InlineData("SOLIDWORKS 2025", "", Category.Engineering)]
    [InlineData("Instagram", "", Category.Chat)]
    [InlineData("Minecraft Launcher", @"C:\x\MinecraftLauncher.exe", Category.Games)]
    [InlineData("Something nobody knows", @"C:\x\zzz.exe", Category.Other)]
    public void Recognises_shortcuts(string name, string? target, Category expected) => Assert.Equal(expected, Of(name, target));

    [Fact] public void Plain_files_folders_and_system_items()
    {
        Assert.Equal(Category.Documents, Of("chrome notes.txt", null, IconKind.File, @"C:\d\chrome notes.txt"));
        Assert.Equal(Category.Pictures, Of("photo", null, IconKind.File, @"C:\d\photo.JPG"));
        Assert.Equal(Category.Projects, Of("plan", null, IconKind.File, @"C:\d\plan.dwg"));
        Assert.Equal(Category.Archives, Of("backup", null, IconKind.File, @"C:\d\backup.zip"));
        Assert.Equal(Category.Files, Of("thing", null, IconKind.File, @"C:\d\thing.qqq"));
        Assert.Equal(Category.Folders, Of("Games", null, IconKind.Folder, @"C:\d\Games"));
        Assert.Equal(Category.System, Of("Recycle Bin", null, IconKind.System, "::{645FF040}"));
        Assert.Equal(Category.Browser, Of("firefox", null, IconKind.File, @"C:\d\firefox.exe"));
    }

    [Fact] public void Short_words_do_not_match_inside_other_words() => Assert.Equal(Category.Other, Of("Steady Ideas", @"C:\x\steadyideas.exe"));
}
