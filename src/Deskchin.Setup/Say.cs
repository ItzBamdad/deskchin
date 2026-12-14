namespace Deskchin.Setup;

/// <summary>What the installer says when something is in the way, in both languages side by side.</summary>
static class Say
{
    public static string Pick(string language, string en, string fa) => language == "fa" ? fa : en;
    public static string About(string l) => Pick(l, "Arranges your desktop icons in the layout you pick", "آیکون‌های دسکتاپت رو با مدلی که انتخاب می‌کنی می‌چینه");

    public static (string Head, string Text) Failed(string l, Trouble why) => why switch
    {
        Trouble.Open => (Pick(l, "Deskchin is still open", "دسک‌چین هنوز بازه"), Pick(l, "Close its window, then try again.", "پنجره‌ش رو ببند و دوباره امتحان کن.")),
        Trouble.Space => (Pick(l, "Not enough room", "جا کمه"), Pick(l, "Deskchin needs about 200 MB on this drive.", "دسک‌چین حدود ۲۰۰ مگابایت روی این درایو جا می‌خواد.")),
        Trouble.Denied => (Pick(l, "This folder is locked", "این پوشه اجازه نمی‌ده"), Pick(l, "Windows does not let your account write here.", "ویندوز نمی‌ذاره حساب تو اینجا چیزی بنویسه.")),
        Trouble.Damaged => (Pick(l, "This file is incomplete", "این فایل ناقصه"), Pick(l, "Download the installer again and run the new one.", "اینستالر رو دوباره دانلود کن و فایل تازه رو اجرا کن.")),
        Trouble.WrongWindows => (Pick(l, "This file is for another PC", "این فایل برای سیستم دیگه‌ایه"), Pick(l, "Your processor needs a different file. The universal one works everywhere.", "پردازنده‌ت فایل دیگه‌ای می‌خواد. فایل یونیورسال روی همه کار می‌کنه.")),
        _ => (Pick(l, "That did not work", "نشد"), Pick(l, "Restart Windows and try again.", "ویندوز رو ری‌استارت کن و دوباره امتحان کن."))
    };
}
