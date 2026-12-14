namespace Deskchin.Core;

/// <summary>Works out what each icon is for, from the strongest evidence to the weakest.</summary>
public static class Classifier
{
    // Matched against whole words of the executable name first, then of the icon's own name.
    static readonly (Category Category, string[] Words)[] Known =
    [
        (Category.Ai, ["claude", "chatgpt", "gemini", "copilot", "ollama", "lm studio", "perplexity", "jan", "midjourney"]),
        (Category.Browser, ["chrome", "msedge", "edge", "firefox", "brave", "opera", "launcher opera", "vivaldi", "tor browser", "arc", "chromium", "librewolf", "zen browser", "waterfox", "safari", "epiphany", "gnome web", "konqueror", "falkon", "duckduckgo", "browser", "مرورگر"]),
        (Category.Chat, ["telegram", "whatsapp", "discord", "slack", "signal", "skype", "teams", "ms teams", "zoom", "viber", "messenger", "wechat", "instagram", "facebook", "twitter", "linkedin", "tiktok", "snapchat", "reddit", "pinterest", "eitaa", "bale", "rubika", "soroush", "thunderbird", "facetime", "imessage", "geary", "kmail", "konversation", "outlook", "olk", "mail", "ایتا", "بله", "روبیکا", "سروش", "واتساپ", "تلگرام", "اینستاگرام"]),
        (Category.Office, ["winword", "word", "excel", "powerpnt", "powerpoint", "onenote", "access", "libreoffice", "soffice", "acrobat", "acrord32", "foxit", "foxitpdfreader", "sumatrapdf", "notion", "obsidian", "evernote", "wps", "pdf", "calendar", "todoist", "okular", "evince", "calligra", "onlyoffice", "kontact", "goodnotes"]),
        (Category.Development, ["code", "devenv", "visual studio", "cursor", "windsurf", "rider", "rider64", "pycharm", "pycharm64", "idea64", "intellij", "webstorm", "webstorm64", "phpstorm", "clion", "android studio", "studio64", "sublime", "sublime text", "notepad++", "git", "github", "githubdesktop", "gitkraken", "docker", "docker desktop", "postman", "insomnia", "terminal", "powershell", "putty", "wsl", "ubuntu", "unity hub", "godot", "xampp", "mysql", "dbeaver", "figma to code", "xcode", "iterm", "iterm2", "ghostty", "alacritty", "konsole", "gnome terminal", "gnome-terminal", "ptyxis", "gnome builder", "kdevelop", "vscodium", "tableplus"]),
        (Category.Engineering, ["autocad", "acad", "civil 3d", "revit", "navisworks", "inventor", "fusion 360", "fusion360", "solidworks", "sldworks", "catia", "cnext", "ansys", "ansys workbench", "runwb2", "abaqus", "comsol", "comsol multiphysics", "matlab", "simulink", "labview", "etabs", "sap2000", "tekla", "tekla structures", "sketchup", "rhino", "rhinoceros", "creo", "siemens nx", "solid edge", "freecad", "altium", "altium designer", "kicad", "eagle", "proteus", "multisim", "ltspice", "quartus", "vivado", "arduino", "arduino ide", "tia portal", "step 7", "codesys", "aspen plus", "aspen hysys", "hysys", "cura", "ultimaker cura", "prusaslicer", "bambu studio", "arcgis", "arcgis pro", "qgis", "lumion", "ida icaps", "carrier hap", "mathcad", "minitab", "primavera", "اتوکد", "متلب"]),
        (Category.Creative, ["photoshop", "illustrator", "afterfx", "after effects", "premiere", "premiere pro", "adobe premiere", "indesign", "lightroom", "figma", "blender", "gimp", "inkscape", "krita", "canva", "davinci", "davinci resolve", "resolve", "capcut", "coreldraw", "cinema 4d", "3ds max", "3dsmax", "maya", "fl studio", "fl64", "ableton", "audacity", "final cut pro", "imovie", "logic pro", "logic pro x", "garageband", "pixelmator", "pixelmator pro", "affinity designer", "affinity photo", "affinity publisher", "darktable", "rawtherapee", "kdenlive", "shotcut", "openshot", "lmms", "ardour", "scribus", "paint", "mspaint", "paint.net"]),
        (Category.Media, ["vlc", "spotify", "wmplayer", "media player", "potplayer", "potplayermini64", "kmplayer", "mpc-hc64", "mpc-hc", "aimp", "itunes", "foobar2000", "netflix", "youtube", "plex", "stremio", "obs", "obs64", "obs studio", "tv", "iptv", "music", "radio", "apple music", "apple tv", "quicktime player", "iina", "photo booth", "voice memos", "rhythmbox", "celluloid", "haruna", "gwenview", "shotwell", "handbrake", "filimo", "فیلیمو"]),
        (Category.Games, ["steam", "epicgameslauncher", "epic games", "epic games launcher", "riot client", "riotclientservices", "valorant", "league of legends", "battle.net", "origin", "ea", "eadesktop", "ubisoft connect", "uplay", "gog galaxy", "minecraft", "minecraftlauncher", "roblox", "robloxplayerbeta", "xbox", "playnite", "genshin impact", "fortnite", "cs2", "dota", "gta", "fivem", "lutris", "heroic", "heroic games launcher", "prismlauncher", "retroarch", "supertuxkart", "game", "بازی"]),
        (Category.Tools, ["7zfm", "7-zip", "winrar", "everything", "powertoys", "anydesk", "teamviewer", "rustdesk", "localsend", "download manager", "idman", "idm", "internet download manager", "qbittorrent", "utorrent", "v2rayn", "v2ray", "nekoray", "hiddify", "clash", "clash verge", "vpn", "wireguard", "openvpn", "openvpn-gui", "ccleaner", "cpuz", "cpu-z", "gpu-z", "hwinfo64", "hwmonitor", "rufus", "virtualbox", "vmware", "sharex", "lightshot", "nvidia app", "geforce experience", "armoury crate", "logitech g hub", "remote desktop", "mstsc", "deskchin", "dropbox", "onedrive", "google drive", "manager", "cleaner", "driver", "system settings", "system preferences", "app store", "activity monitor", "disk utility", "calculator", "raycast", "appcleaner", "the unarchiver", "keka", "parallels", "parallels desktop", "utm", "little snitch", "cleanmymac", "cleanmymac x", "1password", "bitwarden", "keepassxc", "keychain access", "nautilus", "file roller", "gnome software", "app center", "ubuntu software", "software updater", "synaptic", "gparted", "timeshift", "balenaetcher", "extension manager", "system monitor", "kcalc", "flameshot", "remmina", "kde connect"]),
    ];

    // Apps with everyday words for names. They only count when the whole name is that word, so "My notes" stays what it is.
    static readonly (Category Category, string[] Names)[] KnownExactly =
    [
        (Category.Browser, ["orion"]),
        (Category.Chat, ["messages", "element", "evolution", "fractal"]),
        (Category.Office, ["pages", "numbers", "keynote", "notes", "reminders", "preview", "papers", "bear", "craft"]),
        (Category.Development, ["warp", "kitty", "kate", "zed", "tower", "fork", "simulator", "boxes", "meld"]),
        (Category.Creative, ["sketch", "motion", "compressor"]),
        (Category.Media, ["photos", "podcasts", "elisa", "totem", "showtime"]),
        (Category.Games, ["chess"]),
        (Category.Tools, ["finder", "clock", "launchpad", "alfred", "rectangle", "files", "dolphin", "ark", "discover", "settings", "tweaks", "transmission", "spectacle"]),
    ];

    static readonly (string Part, Category Category)[] KnownPaths =
    [
        (@"\steamapps\", Category.Games), (@"\epic games\", Category.Games), (@"\riot games\", Category.Games), (@"\gog galaxy\games\", Category.Games), (@"\xboxgames\", Category.Games),
        (@"\microsoft office\", Category.Office), ("/steamapps/", Category.Games), ("/jetbrains/", Category.Development), (@"\jetbrains\", Category.Development), (@"\adobe\", Category.Creative),
    ];

    static readonly (Category Category, string[] Types)[] FileTypes =
    [
        (Category.Documents, [".pdf", ".doc", ".docx", ".odt", ".rtf", ".txt", ".md", ".xls", ".xlsx", ".xlsm", ".ods", ".csv", ".ppt", ".pptx", ".odp", ".epub", ".pages", ".numbers", ".key", ".one"]),
        (Category.Pictures, [".jpg", ".jpeg", ".png", ".gif", ".bmp", ".webp", ".heic", ".avif", ".tif", ".tiff", ".svg", ".ico", ".raw", ".cr2", ".nef", ".arw", ".dng"]),
        (Category.Recordings, [".mp4", ".mkv", ".mov", ".avi", ".wmv", ".webm", ".m4v", ".flv", ".3gp", ".mp3", ".wav", ".flac", ".m4a", ".aac", ".ogg", ".opus", ".wma", ".srt", ".m3u", ".m3u8"]),
        (Category.Projects, [".dwg", ".dxf", ".rvt", ".sldprt", ".sldasm", ".slddrw", ".step", ".stp", ".iges", ".igs", ".stl", ".3mf", ".obj", ".fbx", ".skp", ".ipt", ".iam", ".f3d", ".mat", ".slx", ".edb", ".psd", ".ai", ".indd", ".xd", ".fig", ".blend", ".max", ".aep", ".prproj", ".drp", ".flp", ".als", ".cdr", ".sln", ".ipynb", ".py", ".js", ".ts", ".html", ".css", ".json", ".xml", ".cs", ".cpp", ".c", ".h", ".java", ".sql", ".m"]),
        (Category.Archives, [".zip", ".rar", ".7z", ".tar", ".gz", ".xz", ".cab", ".iso", ".img", ".dmg", ".pkg", ".bz2", ".zst", ".tgz", ".deb", ".rpm"]),
    ];

    /// <summary>The kind of document behind an icon, such as ".pdf". Null for programs, folders and links.</summary>
    public static string? FileType(DesktopIcon icon)
    {
        var path = icon.Kind switch { IconKind.File => icon.Path, IconKind.Shortcut => icon.Target ?? "", _ => "" };
        if (path.StartsWith("file://", StringComparison.Ordinal)) path = Uri.UnescapeDataString(path[7..]);
        if (path.Length == 0 || icon.Kind == IconKind.Shortcut && (path.Contains('!') || IsApp(icon)) || path.Contains("://", StringComparison.Ordinal) || path.StartsWith("steam:", StringComparison.OrdinalIgnoreCase) || IsProgram(path)) return null;
        var type = Path.GetExtension(path).ToLowerInvariant(); return type.Length is > 1 and < 9 ? type : null;
    }

    static Category ByType(string? type) => FileTypes.FirstOrDefault(t => t.Types.Contains(type), (Category.Files, [])).Category;

    public static Category Classify(DesktopIcon icon)
    {
        if (icon.Kind == IconKind.System) return Category.System;
        if (icon.Kind == IconKind.Folder) return Category.Folders;

        var target = icon.Target ?? "";
        if (target.StartsWith("steam:", StringComparison.OrdinalIgnoreCase) || target.StartsWith("com.epicgames", StringComparison.OrdinalIgnoreCase)) return Category.Games;
        if (icon.Kind == IconKind.File && !IsProgram(icon.Path)) return ByType(FileType(icon));

        if (Match(FileStem(target)) is { } byProgram) return byProgram;
        if (Match(icon.Name) is { } byName) return byName;
        foreach (var (category, names) in KnownExactly) if (IsApp(icon) && (names.Contains(FileStem(target).ToLowerInvariant()) || names.Contains(FileStem(icon.Name).ToLowerInvariant()))) return category;
        foreach (var (part, category) in KnownPaths)
            if (target.Contains(part, StringComparison.OrdinalIgnoreCase)) return category;

        if (target.StartsWith("http", StringComparison.OrdinalIgnoreCase)) return Category.Browser;
        if (icon.Kind == IconKind.Shortcut && target.Length > 0 && !IsProgram(target) && FileType(icon) is { } type) return ByType(type);
        return Category.Other;
    }

    /// <summary>An app on a Mac or on Linux. There, a program's file name often has no extension, or one that means nothing.</summary>
    static bool IsApp(DesktopIcon icon) => icon.Path.EndsWith(".desktop", StringComparison.OrdinalIgnoreCase) && icon.Target?.StartsWith("file:", StringComparison.Ordinal) != true || (icon.Target ?? icon.Path).EndsWith(".app", StringComparison.OrdinalIgnoreCase);
    static bool IsProgram(string path) => Path.GetExtension(path).ToLowerInvariant() is ".exe" or ".msi" or ".bat" or ".cmd" or ".lnk" or ".url" or ".appref-ms" or ".app" or ".desktop" or ".appimage" or ".webloc" or ".inetloc";
    static string FileStem(string path) { var name = path[(path.LastIndexOfAny(['\\', '/']) + 1)..]; var dot = name.LastIndexOf('.'); return dot > 0 ? name[..dot] : name; }

    /// <summary>The longest known phrase wins, so "Visual Studio Code" beats a shorter accidental match.</summary>
    static Category? Match(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        var padded = " " + Words(text) + " "; Category? best = null; var length = 0;
        foreach (var (category, words) in Known)
            foreach (var word in words)
                if (word.Length > length && padded.Contains(" " + word + " ", StringComparison.Ordinal)) { best = category; length = word.Length; }
        return best;
    }

    /// <summary>Lower-cases and splits "HomeTV" or "my_app" into words while keeping names such as "7-zip" whole.</summary>
    static string Words(string text)
    {
        var s = new System.Text.StringBuilder(text.Length + 8);
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (c is '_' or '(' or ')' or '[' or ']' or ',' or '|' or ':') { s.Append(' '); continue; }
            s.Append(char.ToLowerInvariant(c));
        }
        var plain = s.ToString();
        var split = System.Text.RegularExpressions.Regex.Replace(text, "(?<=[a-z])(?=[A-Z])", " ").ToLowerInvariant();
        return split == plain ? plain : plain + " " + split;
    }
}
