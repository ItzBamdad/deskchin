using Deskchin.Core;
using Deskchin.Render;
namespace Deskchin.App;

/// <summary>Every word in the interface, in both languages. Button names follow the brand guide and never change.</summary>
static class Text
{
    public static bool Fa { get; set; }
    static string T(string en, string fa) => Fa ? fa : en;
    /// <summary>Persian digits in Persian, Latin digits in English.</summary>
    public static string N(int n) => Fa ? string.Concat(n.ToString().Select(c => char.IsDigit(c) ? (char)('۰' + c - '0') : c)) : n.ToString();
    static string Icons(int n) => n == 1 ? "1 icon" : $"{n} icons";

    public static string AppName => T("Deskchin", "دسک‌چین");
    public static string Question => T("How should I arrange it?", "چه مدلی بچینم؟");
    public static string Found(int n) => T($"{Icons(n)} on your desktop. Hover a layout to see them move.", $"{N(n)} آیکون روی دسکتاپته. موس رو ببر روی هر مدل تا حرکتشون رو ببینی.");
    public static string Empty => T("There are no icons on your desktop to arrange.", "روی دسکتاپت آیکونی برای چیدن نیست.");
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
    public static string LookNote(int change, int leave, int admin)
    {
        var s = T($"Redraws {Icons(change)} over your wallpaper.", $"{N(change)} آیکون روی والپیپرت دوباره کشیده می‌شه.");
        if (leave > 0) s += " " + T(leave == 1 ? "1 ordinary file or folder stays as it is." : $"{leave} ordinary files and folders stay as they are.", $"{N(leave)} فایل یا پوشه‌ی معمولی همون‌طور می‌مونه.");
        if (admin > 0) s += " " + T(admin == 1 ? "1 is shared by everyone on this PC, so Windows asks for admin access." : $"{admin} are shared by everyone on this PC, so Windows asks for admin access.", $"{N(admin)} تاش بین کاربرهای این سیستم مشترکه، پس ویندوز اجازه‌ی ادمین می‌خواد.");
        return s;
    }
    public static string AutoArrangeNote => T("Windows is set to auto arrange icons. Deskchin turns that off, and Put back turns it on again.", "ویندوز روی چیدن خودکار آیکون‌هاست. دسک‌چین خاموشش می‌کنه و «برگردون» دوباره روشنش می‌کنه.");
    public static string SnapNote => T("This shape sits between grid lines, so “Align icons to grid” gets turned off. Put back turns it on again.", "این شکل بین خط‌های شبکه می‌افته، پس «تراز با شبکه»‌ی ویندوز خاموش می‌شه. «برگردون» دوباره روشنش می‌کنه.");

    public static string Working => T("Arranging…", "دارم می‌چینم…");
    public static string Drawing => T("Drawing icons…", "دارم آیکون‌ها رو می‌کشم…");
    public static string Done(int moved, int stuck) => T($"{Icons(moved)} arranged.", $"{N(moved)} آیکون چیده شد.") + (stuck > 0 ? " " + T($"Windows did not move {stuck}.", $"ویندوز {N(stuck)} تا رو جابه‌جا نکرد.") : "");
    public static string Drawn(int n) => T($"{Icons(n)} redrawn.", $"{N(n)} آیکون دوباره کشیده شد.");
    public static string Refused(int n) => T($"{Icons(n)} stayed as they were, because admin access was not given.", $"{N(n)} آیکون همون‌طور موند، چون اجازه‌ی ادمین داده نشد.");
    public static string Restored => T("Everything is back where it was.", "همه‌چی برگشت سر جاش.");
    public static string WallpaperChanged => T("Your wallpaper changed, so the icons no longer match it.", "والپیپرت عوض شده و آیکون‌ها دیگه بهش نمی‌خورن.");
    public static string ThemeChanged(IconLook now) => T($"Your desktop icons are still {(now == IconLook.Glass ? "Graphite" : "Glass")}.", $"آیکون‌های دسکتاپت هنوز {(now == IconLook.Glass ? "گرافیتی" : "شیشه‌ای")} هستن.");
    public static string NoDesktop => T("Windows is not showing the desktop right now. Wait for the taskbar to come back, then try again.", "ویندوز الان دسکتاپ رو نشون نمی‌ده. صبر کن تسک‌بار برگرده، بعد دوباره امتحان کن.");
    public static string Failed(string why) => T($"That did not work, and your saved layout is safe. Windows said: {why}", $"نشد، ولی چیدمان ذخیره‌شده‌ت سر جاشه. ویندوز گفت: {why}");

    public static (string Name, string Note) Layout(LayoutKind k) => k switch
    {
        LayoutKind.Columns => (T("Columns", "ستونی"), T("Down the side, one group after another", "از کنار صفحه، دسته پشت دسته")),
        LayoutKind.Groups => (T("Groups", "دسته‌ای"), T("Each group in its own block", "هر دسته توی بلوک خودش")),
        LayoutKind.Zones => (T("Four zones", "چهار ناحیه"), T("A corner for each kind of work", "هر گوشه‌ی صفحه برای یه کار")),
        LayoutKind.Minimal => (T("Minimal", "مینیمال"), T("A few neat rows in the middle", "چند ردیف جمع‌وجور وسط صفحه")),
        LayoutKind.Dock => (T("Dock", "داک"), T("Along the bottom, by the taskbar", "پایین صفحه، کنار تسک‌بار")),
        LayoutKind.Frame => (T("Frame", "قاب"), T("Around the edge, wallpaper in view", "دور تا دور، والپیپر وسط باز")),
        LayoutKind.Circle => (T("Circle", "دایره"), T("One ring in the middle", "یه حلقه وسط صفحه")),
        _ => (T("Heart", "قلب"), T("For when you feel like it", "برای وقتی که دلت خواست")),
    };
    public static (string Name, string Note) Keep => (T("My own layout", "چیدمان خودم"), T("Icons stay where they are. Only their look changes.", "آیکون‌ها سر جاشون می‌مونن و فقط ظاهرشون عوض می‌شه."));

    public static string Of(Category c) => c switch
    {
        Category.System => T("System", "سیستم"), Category.Browser => T("Browsers", "مرورگر"), Category.Ai => T("AI", "هوش مصنوعی"), Category.Chat => T("Chat", "پیام‌رسان"),
        Category.Office => T("Office", "اداری"), Category.Development => T("Coding", "برنامه‌نویسی"), Category.Creative => T("Creative", "طراحی و خلاقیت"), Category.Media => T("Music and video", "موسیقی و ویدیو"),
        Category.Games => T("Games", "بازی"), Category.Tools => T("Tools", "ابزار"), Category.Folders => T("Folders", "پوشه‌ها"), Category.Files => T("Files", "فایل‌ها"), _ => T("Other", "بقیه"),
    };
}
