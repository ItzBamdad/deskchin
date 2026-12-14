using Deskchin.Core;
using Deskchin.Render;
namespace Deskchin.Shared;

/// <summary>The desktops Deskchin knows. A few sentences name the one it is running on.</summary>
public enum Os { Windows, Mac, Gnome, Kde }

/// <summary>Every word in the interface, in both languages. Button names follow the brand guide and never change.</summary>
public static class Text
{
    public static bool Fa { get; set; }
    public static Os On { get; set; }
    /// <summary>Who moves the icons, as the subject of a sentence.</summary>
    static string Mover => On switch { Os.Mac => T("Finder", "فایندر"), Os.Gnome => T("Ubuntu", "اوبونتو"), Os.Kde => "KDE", _ => T("Windows", "ویندوز") };
    static string T(string en, string fa) => Fa ? fa : en;
    /// <summary>Persian digits in Persian, Latin digits in English.</summary>
    public static string N(int n) => Fa ? string.Concat(n.ToString().Select(c => char.IsDigit(c) ? (char)('۰' + c - '0') : c)) : n.ToString();
    static string Icons(int n) => n == 1 ? "1 icon" : $"{n} icons";

    public static string AppName => T("Deskchin", "دسک‌چین");
    public static string Question => T("How should I arrange it?", "چه مدلی بچینم؟");
    public static string Found(int n) => T($"{Icons(n)} on your desktop. Hover a layout to see them move.", $"{N(n)} آیکون روی دسکتاپته. موس رو ببر روی هر مدل تا حرکتشون رو ببینی.");
    public static string Empty => T("There are no icons on your desktop to arrange.", "روی دسکتاپت آیکونی برای چیدن نیست.");
    public static string Reading => T("Looking at your desktop…", "دارم دسکتاپت رو نگاه می‌کنم…") + (On == Os.Mac ? "\n" + T("If macOS asks whether Deskchin may control Finder, choose Allow. That is how it moves your icons.", "اگه مک پرسید دسک‌چین می‌تونه فایندر رو کنترل کنه، Allow رو بزن. آیکون‌ها رو از همین راه جابه‌جا می‌کنه.") : "");
    public static string Arrange => T("Arrange", "بچین");
    public static string PutBack => T("Put back", "برگردون");
    public static string Back => T("Layouts", "مدل‌ها");
    public static string Retry => T("Try again", "دوباره امتحان کن");
    public static string Redraw => T("Redraw", "دوباره بکش");
    public static string OnlyIcons => T("Keep my layout, change the icons", "چیدمان همین بمونه، آیکون‌ها عوض شن");
    public static string ApplyLook => T("Apply", "اعمال کن");
    public static string Language => T("فارسی", "English");
    public static string LanguageHelp => T("Switch to Persian", "رفتن به انگلیسی");
    public static string ThemeHelp => T("Theme", "تم برنامه");
    public static string Minimise => T("Minimise", "کوچیک کردن");
    public static string Maximise => T("Maximise", "بزرگ کردن");
    public static string Close => T("Close", "بستن");
    public static string Theme(IconLook l) => l == IconLook.Glass ? T("Glass", "شیشه‌ای") : T("Graphite", "گرافیتی");

    public static string MapHint => T("Click an icon to keep it where it is. Right-click to change its group.", "روی هر آیکون بزن تا سر جاش بمونه. برای عوض کردن دسته‌ش راست‌کلیک کن.");
    public static string Pinned => T("stays where it is", "سر جاش می‌مونه");
    public static string PinIt => T("Keep it where it is", "سر جاش بمونه");
    public static string Unpin => T("Let it move", "بذار جابه‌جا شه");
    public static string Group => T("Group", "دسته");
    public static string MapName => T("Preview of your desktop. Use the arrow keys to choose an icon and Space to keep it in place.", "پیش‌نمایش دسکتاپت. با جهت‌نماها آیکون رو انتخاب کن و با Space سر جاش نگهش دار.");

    public static string LookSwitch(IconLook l) => l == IconLook.Glass ? T("Glass icons", "آیکون‌های شیشه‌ای") : T("Graphite icons", "آیکون‌های گرافیتی");
    public static string LookNote(int change, int leave, int admin, bool taskbar)
    {
        var s = T($"Redraws {Icons(change)} over your wallpaper.", $"{N(change)} آیکون روی والپیپرت دوباره کشیده می‌شه.");
        if (leave > 0) s += " " + T(leave == 1 ? "1 ordinary file or folder stays as it is." : $"{leave} ordinary files and folders stay as they are.", $"{N(leave)} فایل یا پوشه‌ی معمولی همون‌طور می‌مونه.");
        if (admin > 0) s += " " + T(admin == 1 ? "1 is shared by everyone on this PC, so Windows asks for admin access." : $"{admin} are shared by everyone on this PC, so Windows asks for admin access.", $"{N(admin)} تاش بین کاربرهای این سیستم مشترکه، پس ویندوز اجازه‌ی ادمین می‌خواد.");
        if (taskbar) s += " " + T("Your desktop icons are as small as the taskbar's, so the taskbar shows the new look too.", "آیکون‌های دسکتاپت هم‌اندازه‌ی تسک‌بارن، پس توی تسک‌بار هم همین شکلی دیده می‌شن.");
        return s;
    }
    public static string AutoArrangeNote => On == Os.Mac ? T("Finder is keeping your icons sorted by itself. Deskchin turns that off, and Put back turns it on again. Finder starts again for this, so its open windows close.", "فایندر آیکون‌ها رو خودش مرتب نگه می‌داره. دسک‌چین خاموشش می‌کنه و «برگردون» دوباره روشنش می‌کنه. برای این کار فایندر یه بار از اول باز می‌شه و پنجره‌های بازش بسته می‌شن.") : On != Os.Windows ? T($"{Mover} is keeping your icons sorted by itself. Deskchin turns that off, and Put back turns it on again.", $"{Mover} آیکون‌ها رو خودش مرتب نگه می‌داره. دسک‌چین خاموشش می‌کنه و «برگردون» دوباره روشنش می‌کنه.") : T("Windows is set to auto arrange icons. Deskchin turns that off, and Put back turns it on again.", "ویندوز روی چیدن خودکار آیکون‌هاست. دسک‌چین خاموشش می‌کنه و «برگردون» دوباره روشنش می‌کنه.");
    /// <param name="fixedGrid">True on desktops where an icon cannot leave the grid.</param>
    public static string SnapNote(bool fixedGrid) => fixedGrid ? T($"{Mover} only allows icons on its grid, so this shape comes out a little stepped.", $"{Mover} فقط روی شبکه‌ی خودش آیکون می‌ذاره، پس این شکل یه کم پله‌پله درمیاد.")
        : On == Os.Mac ? T("This shape sits between grid lines, so Finder’s “Snap to Grid” gets turned off. Put back turns it on again.", "این شکل بین خط‌های شبکه می‌افته، پس «Snap to Grid» فایندر خاموش می‌شه. «برگردون» دوباره روشنش می‌کنه.") : T("This shape sits between grid lines, so “Align icons to grid” gets turned off. Put back turns it on again.", "این شکل بین خط‌های شبکه می‌افته، پس «تراز با شبکه»‌ی ویندوز خاموش می‌شه. «برگردون» دوباره روشنش می‌کنه.");

    public static string Working => T("Arranging…", "دارم می‌چینم…");
    public static string Drawing => T("Drawing icons…", "دارم آیکون‌ها رو می‌کشم…");
    public static string Done(int moved, int stuck) => T($"{Icons(moved)} arranged.", $"{N(moved)} آیکون چیده شد.") + (stuck > 0 ? " " + T($"{Mover} did not move {stuck}.", $"{Mover} {N(stuck)} تا رو جابه‌جا نکرد.") : "");
    public static string Drawn(int n) => T($"{Icons(n)} redrawn.", $"{N(n)} آیکون دوباره کشیده شد.");
    public static string Refused(int n) => T($"{Icons(n)} stayed as they were, because admin access was not given.", $"{N(n)} آیکون همون‌طور موند، چون اجازه‌ی ادمین داده نشد.");
    public static string Restored => T("Everything is back where it was.", "همه‌چی برگشت سر جاش.");
    public static string WallpaperChanged => T("Your wallpaper changed, so the icons no longer match it.", "والپیپرت عوض شده و آیکون‌ها دیگه بهش نمی‌خورن.");
    public static string ThemeChanged(IconLook now) => T($"Your desktop icons are still {(now == IconLook.Glass ? "Graphite" : "Glass")}.", $"آیکون‌های دسکتاپت هنوز {(now == IconLook.Glass ? "گرافیتی" : "شیشه‌ای")} هستن.");
    public static string NoDesktop(Trouble why) => (On, why) switch
    {
        (Os.Mac, Trouble.NoPermission) => T("macOS did not let Deskchin talk to Finder. Open System Settings, then Privacy & Security, then Automation, and turn on Finder under Deskchin. Then try again.", "مک به دسک‌چین اجازه نداد با فایندر کار کنه. برو توی System Settings، بعد Privacy & Security، بعد Automation و زیر اسم Deskchin گزینه‌ی Finder رو روشن کن. بعد دوباره امتحان کن."),
        (Os.Mac, Trouble.Busy) => T("Finder has to start again to turn its own sorting off, but it is busy, maybe copying files. Try again when it is done.", "فایندر باید یه بار از اول باز بشه تا مرتب‌سازی خودش خاموش شه، ولی الان مشغوله؛ شاید داره فایل کپی می‌کنه. وقتی تموم شد دوباره امتحان کن."),
        (Os.Mac, _) => T("Finder is not answering right now. Wait for your desktop icons to come back, then try again.", "فایندر الان جواب نمی‌ده. صبر کن آیکون‌های دسکتاپ برگردن، بعد دوباره امتحان کن."),
        (Os.Gnome, Trouble.NoIcons) => T("This desktop is not showing icons that Deskchin can move. Deskchin works with Ubuntu’s own desktop, with the Desktop Icons NG extension turned on, and with KDE Plasma.", "این دسکتاپ آیکونی نشون نمی‌ده که دسک‌چین بتونه جابه‌جا کنه. دسک‌چین با دسکتاپ خود اوبونتو کار می‌کنه، وقتی افزونه‌ی Desktop Icons NG روشن باشه، و با KDE Plasma."),
        (Os.Kde, Trouble.NoIcons) => T("Your KDE desktop is set not to show icons. Right-click the desktop, open its settings, set Layout to Folder View, then try again.", "دسکتاپ KDE روی حالتیه که آیکون نشون نمی‌ده. روی دسکتاپ راست‌کلیک کن، تنظیماتش رو باز کن و Layout رو بذار روی Folder View، بعد دوباره امتحان کن."),
        (Os.Gnome or Os.Kde, _) => T("Your desktop is not answering right now. Wait a moment, then try again.", "دسکتاپت الان جواب نمی‌ده. یه لحظه صبر کن، بعد دوباره امتحان کن."),
        _ => NoWindowsDesktop,
    };
    static string NoWindowsDesktop => T("Windows is not showing the desktop right now. Wait for the taskbar to come back, then try again.", "ویندوز الان دسکتاپ رو نشون نمی‌ده. صبر کن تسک‌بار برگرده، بعد دوباره امتحان کن.");
    public static string Failed(string why) => T($"That did not work, and your saved layout is safe. {Mover} said: {why}", $"نشد، ولی چیدمان ذخیره‌شده‌ت سر جاشه. {Mover} گفت: {why}");

    /// <param name="screens">Some layouts mean something slightly different on two monitors and on three.</param>
    public static (string Name, string Note) Layout(LayoutKind k, int screens) => k switch
    {
        LayoutKind.Columns => (T("Columns", "ستونی"), T("Down the side, one group after another", "از کنار صفحه، دسته پشت دسته")),
        LayoutKind.ThreeSides => (T("Three sides", "سه‌طرفه"), T("Left and right edges, with a dock on top", "لبه‌ی چپ و راست، با یه داک بالا")),
        LayoutKind.GroupRows => (T("Rows", "ردیفی"), T("One row for each group", "هر دسته یه ردیف")),
        LayoutKind.Groups => (T("Groups", "دسته‌ای"), T("Each group in its own block", "هر دسته توی بلوک خودش")),
        LayoutKind.Zones => (T("Four zones", "چهار ناحیه"), T("A corner for each kind of work", "هر گوشه‌ی صفحه برای یه کار")),
        LayoutKind.Minimal => (T("Minimal", "مینیمال"), T("A few neat rows in the middle", "چند ردیف جمع‌وجور وسط صفحه")),
        LayoutKind.Dock => (T("Dock", "داک"), On switch { Os.Mac => T("Along the bottom, above the Dock", "پایین صفحه، بالای داک مک"), Os.Gnome => T("Along the bottom of the screen", "پایین صفحه"), Os.Kde => T("Along the bottom, by the panel", "پایین صفحه، کنار پنل"), _ => T("Along the bottom, by the taskbar", "پایین صفحه، کنار تسک‌بار") }),
        LayoutKind.Frame => (T("Frame", "قاب"), T("Around the edge, wallpaper in view", "دور تا دور، والپیپر وسط باز")),
        LayoutKind.Circle => (T("Circle", "دایره"), T("One ring in the middle", "یه حلقه وسط صفحه")),
        LayoutKind.Heart => (T("Heart", "قلب"), T("For when you feel like it", "برای وقتی که دلت خواست")),
        LayoutKind.WideThreeSides => (T("Three sides", "سه‌طرفه"), screens == 2 ? T("Far left, far right, and a dock split over both", "چپِ چپ، راستِ راست، و داک بالا بین هر دو") : T("Far left, far right, and a dock over the middle", "چپِ چپ، راستِ راست، و داک بالای وسطی")),
        LayoutKind.WideGroupRows => (T("Rows", "ردیفی"), T("One row for each group, shared between monitors", "هر دسته یه ردیف، تقسیم بین مانیتورها")),
        LayoutKind.ClearMain => screens == 2 ? (T("Clear main screen", "اصلی خالی"), T("Everything on the second monitor", "همه‌چی روی مانیتور دوم")) : (T("Clear centre", "وسط خالی"), T("Icons only on the two sides", "آیکون‌ها فقط روی دو تا کناری")),
        LayoutKind.WorkAndPlay => (T("Work and play", "کار و سرگرمی"), T("Work on the main one, social and media on the other", "کار روی اصلی، سوشال و سرگرمی روی اون یکی")),
        LayoutKind.AppsAndFiles => (T("Apps and files", "برنامه و فایل"), T("Apps on the main one, files on the other", "برنامه‌ها روی اصلی، فایل‌ها روی اون یکی")),
        LayoutKind.OneJobEach => (T("One job each", "هر کدوم یه کار"), T("Files left, work in the middle, social right", "فایل چپ، کار وسط، سوشال راست")),
        LayoutKind.AroundCentre => (T("Around the centre", "دور وسطی"), T("Three sides of the middle monitor, the others clear", "سه طرف مانیتور وسط، کناری‌ها خالی")),
        LayoutKind.OuterEdges => (T("Outer edges", "لبه‌های بیرونی"), T("Two columns, as far apart as they go", "دو ستون، چپِ چپ و راستِ راست")),
        LayoutKind.InnerEdges => screens == 2 ? (T("Along the gap", "کنار مرز"), T("Two columns where the monitors meet", "دو ستون، جایی که مانیتورها به هم می‌رسن")) : (T("Beside the centre", "دو طرف وسطی"), T("On the side monitors, next to the middle one", "روی کناری‌ها، چسبیده به وسطی")),
        LayoutKind.WideDock => (T("Long dock", "داک سرتاسری"), T("One row along the bottom of every monitor", "یه ردیف پایین همه‌ی مانیتورها")),
        _ => (T("Big frame", "قاب بزرگ"), T("One frame around all the monitors", "یه قاب دور همه‌ی مانیتورها")),
    };
    public static string OwnNote => T("Your own layout", "مدل خودت");

    // ---- monitors ----
    public static string Monitors(int n) => T(n == 1 ? "1 monitor" : $"{n} monitors", $"{N(n)} مانیتور");
    public static string MonitorsHelp => T("How many monitors the layout is for", "مدل برای چند مانیتور باشه");
    public static string Monitor(int n) => T($"Monitor {n}", $"مانیتور {N(n)}");
    public static string OnlyLooking(int needs, int has) => T($"These need {needs} monitors and you have {(has == 1 ? "one" : has)} connected, so this is only a preview.", $"این مدل‌ها {N(needs)} مانیتور می‌خوان و الان {N(has)} تا وصله، پس فقط پیش‌نمایشه.");

    // ---- the user's own layouts ----
    public static string MakeOwn => T("Make my own layout", "مدل خودم رو بسازم");
    public static string NewLayout => T("New layout", "مدل تازه");
    public static string EditLayout => T("Edit", "ویرایش");
    public static string Cancel => T("Cancel", "بی‌خیال");
    public static string Save => T("Save layout", "مدل رو ذخیره کن");
    public static string Delete => T("Delete layout", "حذف مدل");
    public static string Deleted(string name) => T($"“{name}” was deleted.", $"«{name}» حذف شد.");
    public static string Undo => T("Undo", "برش گردون");
    public static string LayoutNameLabel => T("Name", "اسم مدل");
    public static string DefaultName(int n) => T($"My layout {n}", $"مدل من {N(n)}");
    public static string MakerHint => T("Drag on the picture to draw an area. Drag an area to move it, or its edge to resize it.", "روی تصویر بکش تا یه ناحیه بسازی. خود ناحیه رو بکش تا جابه‌جا شه، لبه‌ش رو بکش تا اندازه‌ش عوض شه.");
    public static string QuickAreas => T("Add a ready area", "ناحیه‌ی آماده اضافه کن");
    public static string Left => T("Left", "چپ");
    public static string Top => T("Top", "بالا");
    public static string Right => T("Right", "راست");
    public static string Bottom => T("Bottom", "پایین");
    public static string Middle => T("Middle", "وسط");
    public static string Areas => T("Areas", "ناحیه‌ها");
    public static string AreaName(int n) => T($"Area {n}", $"ناحیه {N(n)}");
    public static string WhatGoesHere => T("What goes here?", "چی بیاد اینجا؟");
    public static string EverythingElse => T("Everything that has no area", "هر چی ناحیه نداره");
    public static string HowToFill => T("How are they placed?", "چطور چیده شن؟");
    public static string FillName(Fill f) => f switch { Fill.Centre => T("Centred", "وسط‌چین"), Fill.Start => T("From the start", "از اول"), Fill.Spread => T("Spread out", "پخش"), _ => T("Row per group", "هر دسته یه ردیف") };
    public static string RemoveArea => T("Remove this area", "حذف این ناحیه");
    public static string AreaStatus(int icons, int room) => icons > room ? T($"{Icons(icons)}, room for {room}. The rest go next to it.", $"{N(icons)} آیکون داره و جای {N(room)} تاست. بقیه می‌رن کنارش.") : T($"{Icons(icons)}, room for {room}.", $"{N(icons)} آیکون، جا برای {N(room)} تا.");
    public static string StayPut(int n) => T(n == 1 ? "1 icon has no area and stays where it is." : $"{n} icons have no area and stay where they are.", $"{N(n)} آیکون ناحیه ندارن و سر جاشون می‌مونن.");
    public static string NotSaved => T("The layout was not saved.", "مدل ذخیره نشد.");
    public static string KeepEditing => T("Keep editing", "ادامه‌ی ویرایش");
    public static string MakerStart => T("Draw your first area, or pick a ready one.", "اولین ناحیه رو بکش یا یکی از آماده‌ها رو بزن.");
    public static string MakerName => T("Layout maker. Press Space for the next area, arrow keys to move it, Shift with arrow keys to resize it, Delete to remove it.", "ساخت مدل. با Space ناحیه‌ی بعدی، با جهت‌نماها جابه‌جایی، با Shift و جهت‌نما تغییر اندازه، با Delete حذف.");

    // ---- groups ----
    public static string Groups => T("Groups", "دسته‌ها");
    public static string GroupsHint => T("Drag an icon to another group, or click it to choose one. Layouts follow this order.", "هر آیکون رو بکش روی دسته‌ی دیگه، یا روش بزن و انتخاب کن. مدل‌ها با همین ترتیب می‌چینن.");
    public static string EditGroups => T("Change groups", "تغییر دسته‌ها");
    public static string NewGroup => T("New group", "دسته‌ی تازه");
    public static string GroupNameLabel => T("Group name", "اسم دسته");
    public static string GroupNameHint => T("For example, University", "مثلا دانشگاه");
    public static string Earlier => T("Move earlier", "ببر جلوتر");
    public static string Later => T("Move later", "ببر عقب‌تر");
    public static string DeleteGroup => T("Delete group. Its icons go back to automatic.", "حذف دسته. آیکون‌هاش برمی‌گردن به حالت خودکار.");
    public static string Automatic => T("Let Deskchin decide", "خود دسک‌چین تشخیص بده");
    public static string EmptyGroups => T("Empty groups", "دسته‌های خالی");
    public static string EmptyGroup => T("Drop icons here", "آیکون‌ها رو بنداز اینجا");
    public static string Moved(string icon, string group) => T($"{icon} is in “{group}” now.", $"{icon} رفت توی «{group}».");
    public static string AllOfType(string type) => T($"All {type} files too", $"همه‌ی فایل‌های \u200e{type}\u200e هم بیان");
    public static string TypeRule(string type) => T($"All {type} files", $"همه‌ی \u200e{type}\u200e");
    public static string DropRule => T("Remove this rule", "حذف این قانون");
    public static string DoneButton => T("Done", "تموم شد");

    public static (string Name, string Note) Keep => (T("My own layout", "چیدمان خودم"), T("Icons stay where they are. Only their look changes.", "آیکون‌ها سر جاشون می‌مونن و فقط ظاهرشون عوض می‌شه."));

    public static string Of(Category c) => c switch
    {
        Category.System => T("System", "سیستم"), Category.Browser => T("Browsers", "مرورگر"), Category.Ai => T("AI", "هوش مصنوعی"), Category.Chat => T("Social and chat", "سوشال و پیام‌رسان"),
        Category.Office => T("Office", "اداری"), Category.Development => T("Coding", "برنامه‌نویسی"), Category.Engineering => T("Engineering", "مهندسی"), Category.Creative => T("Creative", "طراحی و خلاقیت"), Category.Media => T("Music and video", "موسیقی و ویدیو"),
        Category.Games => T("Games", "بازی"), Category.Tools => T("Tools", "ابزار"), Category.Folders => T("Folders", "پوشه‌ها"), Category.Documents => T("Documents", "اسناد"), Category.Pictures => T("Pictures", "عکس‌ها"),
        Category.Recordings => T("Video and audio files", "فایل‌های ویدیو و صدا"), Category.Projects => T("Project files", "فایل‌های پروژه"), Category.Archives => T("Archives", "فایل‌های فشرده"), Category.Files => T("Other files", "بقیه‌ی فایل‌ها"), _ => T("Other", "بقیه"),
    };
}
