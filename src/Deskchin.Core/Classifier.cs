namespace Deskchin.Core;

/// <summary>Works out what each icon is for, from the strongest evidence to the weakest.</summary>
public static class Classifier
{
    // Matched against whole words of the executable name first, then of the icon's own name.
    static readonly (Category Category, string[] Words)[] Known =
    [
        (Category.Ai, ["claude", "chatgpt", "gemini", "copilot", "ollama", "lm studio", "perplexity", "jan", "midjourney"]),
        (Category.Browser, ["chrome", "msedge", "edge", "firefox", "brave", "opera", "launcher opera", "vivaldi", "tor browser", "arc", "chromium", "librewolf", "zen browser", "waterfox", "browser", "مرورگر"]),
        (Category.Chat, ["telegram", "whatsapp", "discord", "slack", "signal", "skype", "teams", "ms teams", "zoom", "viber", "messenger", "wechat", "eitaa", "bale", "rubika", "soroush", "thunderbird", "outlook", "olk", "mail", "ایتا", "بله", "روبیکا", "سروش", "واتساپ", "تلگرام"]),
        (Category.Office, ["winword", "word", "excel", "powerpnt", "powerpoint", "onenote", "access", "libreoffice", "soffice", "acrobat", "acrord32", "foxit", "foxitpdfreader", "sumatrapdf", "notion", "obsidian", "evernote", "wps", "pdf", "calendar", "todoist"]),
        (Category.Development, ["code", "devenv", "visual studio", "cursor", "windsurf", "rider", "rider64", "pycharm", "pycharm64", "idea64", "intellij", "webstorm", "webstorm64", "phpstorm", "clion", "android studio", "studio64", "sublime", "sublime text", "notepad++", "git", "github", "githubdesktop", "gitkraken", "docker", "docker desktop", "postman", "insomnia", "terminal", "powershell", "putty", "wsl", "ubuntu", "unity hub", "godot", "xampp", "mysql", "dbeaver", "figma to code"]),
        (Category.Creative, ["photoshop", "illustrator", "afterfx", "after effects", "premiere", "premiere pro", "adobe premiere", "indesign", "lightroom", "figma", "blender", "gimp", "inkscape", "krita", "canva", "davinci", "davinci resolve", "resolve", "capcut", "coreldraw", "cinema 4d", "3ds max", "3dsmax", "maya", "autocad", "acad", "sketchup", "fl studio", "fl64", "ableton", "audacity", "paint", "mspaint", "paint.net"]),
        (Category.Media, ["vlc", "spotify", "wmplayer", "media player", "potplayer", "potplayermini64", "kmplayer", "mpc-hc64", "mpc-hc", "aimp", "itunes", "foobar2000", "netflix", "youtube", "plex", "stremio", "obs", "obs64", "obs studio", "tv", "iptv", "music", "radio", "filimo", "فیلیمو"]),
        (Category.Games, ["steam", "epicgameslauncher", "epic games", "epic games launcher", "riot client", "riotclientservices", "valorant", "league of legends", "battle.net", "origin", "ea", "eadesktop", "ubisoft connect", "uplay", "gog galaxy", "minecraft", "minecraftlauncher", "roblox", "robloxplayerbeta", "xbox", "playnite", "genshin impact", "fortnite", "cs2", "dota", "gta", "fivem", "game", "بازی"]),
        (Category.Tools, ["7zfm", "7-zip", "winrar", "everything", "powertoys", "anydesk", "teamviewer", "rustdesk", "localsend", "download manager", "idman", "idm", "internet download manager", "qbittorrent", "utorrent", "v2rayn", "v2ray", "nekoray", "hiddify", "clash", "clash verge", "vpn", "wireguard", "openvpn", "openvpn-gui", "ccleaner", "cpuz", "cpu-z", "gpu-z", "hwinfo64", "hwmonitor", "rufus", "virtualbox", "vmware", "sharex", "lightshot", "nvidia app", "geforce experience", "armoury crate", "logitech g hub", "remote desktop", "mstsc", "deskchin", "dropbox", "onedrive", "google drive", "manager", "cleaner", "driver"]),
    ];

    static readonly (string Part, Category Category)[] KnownPaths =
    [
        (@"\steamapps\", Category.Games), (@"\epic games\", Category.Games), (@"\riot games\", Category.Games), (@"\gog galaxy\games\", Category.Games), (@"\xboxgames\", Category.Games),
        (@"\microsoft office\", Category.Office), (@"\jetbrains\", Category.Development), (@"\adobe\", Category.Creative),
    ];

    public static Category Classify(DesktopIcon icon)
    {
        if (icon.Kind == IconKind.System) return Category.System;
        if (icon.Kind == IconKind.Folder) return Category.Folders;

        var target = icon.Target ?? "";
        if (target.StartsWith("steam:", StringComparison.OrdinalIgnoreCase) || target.StartsWith("com.epicgames", StringComparison.OrdinalIgnoreCase)) return Category.Games;
        if (icon.Kind == IconKind.File && !IsProgram(icon.Path)) return Category.Files;

        if (Match(FileStem(target)) is { } byProgram) return byProgram;
        if (Match(icon.Name) is { } byName) return byName;
        foreach (var (part, category) in KnownPaths)
            if (target.Contains(part, StringComparison.OrdinalIgnoreCase)) return category;

        if (target.StartsWith("http", StringComparison.OrdinalIgnoreCase)) return Category.Browser;
        if (icon.Kind == IconKind.Shortcut && target.Length > 0 && !IsProgram(target) && Path.GetExtension(target).Length is > 1 and < 6) return Category.Files;
        return Category.Other;
    }

    static bool IsProgram(string path) => Path.GetExtension(path).ToLowerInvariant() is ".exe" or ".msi" or ".bat" or ".cmd" or ".lnk" or ".url" or ".appref-ms";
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
