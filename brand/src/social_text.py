"""The words for social media -> brand/social/README.md and README.fa.md. Stops if a text is longer than its network allows."""
from pathlib import Path
O=Path(__file__).resolve().parent.parent/"social"; LINK="github.com/ItzBamdad/deskchin"; NAME="Deskchin | دسک‌چین"
SHORT="""هر آیکون، سر جاش.
آیکون‌های دسکتاپ ویندوزت رو با مدل دلخواهت می‌چینه.
Every icon in its place.
Free and open source, for Windows."""
LONG="""تو مدلش رو انتخاب کن، چیدنش با دسک‌چین.
دسک‌چین آیکون‌های دسکتاپ ویندوزت رو می‌شناسه، دسته‌بندی می‌کنه و هر کدوم رو سر جاش می‌ذاره. اول پیش‌نمایش می‌بینی، بعد می‌چینی. پشیمون شدی؟ با یه کلیک همه‌چی برمی‌گرده. رایگان و متن‌باز.

You pick the layout. Deskchin does the arranging.
Deskchin recognises the icons on your Windows desktop, groups them, and puts each one in its place. You see a preview first. Changed your mind? One click puts everything back. Free and open source."""
# network, limit in characters, text
BIOS=[("Name everywhere","اسم توی همه‌جا",64,NAME),
 ("Instagram and Threads","اینستاگرام و تردز",150,SHORT),
 ("X","ایکس",160,SHORT),
 ("TikTok","تیک‌تاک",80,"هر آیکون، سر جاش.\nEvery icon in its place.\nFree, for Windows."),
 ("YouTube channel description","توضیح کانال یوتیوب",1000,LONG+"\n\n"+LINK),
 ("Telegram channel description","توضیح کانال تلگرام",255,"هر آیکون، سر جاش. خبرها، نسخه‌های تازه و ترفندهای دسک‌چین، برنامه‌ی رایگان چیدن آیکون‌های دسکتاپ ویندوز.\n\nEvery icon in its place. News, new versions and tips for Deskchin, the free desktop icon arranger."),
 ("LinkedIn tagline","شعار لینکدین",120,"Every icon in its place. | هر آیکون، سر جاش. | Free, open-source desktop arranger for Windows"),
 ("LinkedIn About","معرفی لینکدین",2000,LONG+"\n\n"+LINK),
 ("Facebook Page intro","معرفی صفحه‌ی فیس‌بوک",101,"هر آیکون، سر جاش. | Every icon in its place.\nFree and open source, for Windows.")]
CAPTIONS=[("post-1-hello","دسکتاپت چند تا آیکون داره؟ دسک‌چین همه‌شون رو سر جاشون می‌ذاره. تو فقط مدلش رو انتخاب کن.","How many icons are on your desktop? Deskchin puts every one in its place. You just pick the layout."),
 ("post-2-pick","ستونی، دسته‌ای، داک، قاب یا حتی قلب. تو کدوم رو برمی‌داری؟","Columns, groups, a dock, a frame, even a heart. Which one is yours?"),
 ("post-3-preview","قبل از اینکه چیزی جابه‌جا شه، نتیجه رو روی دسکتاپ خودت می‌بینی. خوشت اومد؟ بچین.","You see the result on your own desktop before anything moves. Like it? Arrange."),
 ("post-4-monitors","یه ستون توی هر لبه و یه داک بینشون. برای دو و سه مانیتور مدل جدا داریم.","A column on each far edge and a dock in between. There are layouts made for two and three monitors."),
 ("post-5-themes","شیشه‌ای برای روز، گرافیتی برای شب. آیکون‌های دسکتاپت هم می‌تونن هم‌رنگش بشن.","Glass for light, Graphite for dark. Your desktop icons can match."),
 ("post-6-put-back","چیدمان قبلیت همیشه ذخیره می‌شه. «برگردون» رو بزن و انگار نه انگار.","Your old arrangement is always saved. Press Put back and it is as if nothing happened."),
 ("post-7-groups","برنامه‌ها، بازی‌ها، عکس‌ها و اسناد رو از هم جدا می‌کنه. دسته‌ی خودت رو هم می‌تونی بسازی.","It sorts apps, games, pictures and documents. You can make your own groups too."),
 ("post-8-your-own","هیچ‌کدوم از مدل‌ها نشد؟ روی تصویر دسکتاپت ناحیه بکش و بگو توی هر کدوم چی بیاد.","None of the layouts fit? Draw areas on a picture of your desktop and choose what goes in each."),
 ("post-9-open-source","کدش بازه، رایگانه و چیزی از سیستمت بیرون نمی‌فرسته.","The code is open, it is free, and it sends nothing from your PC.")]
TAGS="#دسک_چین #دسکتاپ #ویندوز #متن_باز\n#Deskchin #DesktopSetup #Windows #OpenSource"
FILES=[("profile.png","Profile picture for every network. It survives a round crop.","عکس پروفایل همه‌ی شبکه‌ها. با برش گرد هم چیزی ازش کم نمی‌شه."),
 ("instagram/post-1 … post-9","Nine ready posts (3:4). Post 9 goes up first and post 1 last, so the grid reads in order.","نه پست آماده (۳:۴). از پست ۹ شروع کن و ۱ رو آخر بذار تا صفحه به ترتیب دیده بشه."),
 ("instagram/story-hello.png","First story","اولین استوری"),("instagram/*-blank.png","Empty post, story and Reel cover for your own words","پست، استوری و کاور ریلز خالی، برای متن خودت"),
 ("instagram/highlight-*.png","Highlight covers, names below","کاور هایلایت‌ها، اسم‌هاشون پایین هست"),
 ("youtube/banner.png","Channel banner. The names stay inside the part every device shows.","بنر کانال. اسم‌ها توی بخشی‌ان که همه‌ی دستگاه‌ها نشون می‌دن."),("youtube/watermark.png","Video watermark","واترمارک ویدیو"),("youtube/thumbnail-*.png","First video cover, and an empty one","کاور ویدیوی اول و یه کاور خالی"),
 ("x/header.png","X header","هدر ایکس"),("linkedin/page-cover.png","LinkedIn Page cover","کاور صفحه‌ی لینکدین"),("linkedin/personal-cover.png","Cover for your own LinkedIn profile","کاور پروفایل شخصیت توی لینکدین"),("facebook/cover.png","Facebook Page cover","کاور صفحه‌ی فیس‌بوک"),("link-preview.png","Picture shown with shared links","عکسی که کنار لینک دیده می‌شه")]
HIGH=[("about","دسک‌چین | About"),("layouts","مدل‌ها | Layouts"),("download","دانلود | Download"),("help","راهنما | Help"),("you","دسکتاپ شما | Yours")]
fa=str.maketrans("0123456789","۰۱۲۳۴۵۶۷۸۹")
def main():
    for e,f,n,t in BIOS: assert len(t.encode("utf-16-le"))//2<=n,(e,len(t))
    block=lambda t:f"```text\n{t}\n```\n"; L=lambda t:len(t)
    en="# Deskchin on social media\n\nEnglish | [فارسی](README.fa.md)\n\n![Deskchin](link-preview.png)\n\nEvery picture is one scene in two themes: Graphite with English on the left, Glass with Persian on the right. The line between them leans 14°, like the orange tile.\n\n## Pictures\n\n| File | Use |\n|---|---|\n"
    en+="".join(f"| `{a}` | {b} |\n" for a,b,_ in FILES)+"\n## Bios\n\nCopy them as they are. Both languages fit inside each limit.\n\n"+"".join(f"**{e}** ({L(t)} of {n} characters)\n\n{block(t)}\n" for e,f,n,t in BIOS)
    en+=f"**Link:** `{LINK}`\n\nIt opens for other people only after the repository is public.\n\n## Highlights\n\n| Cover | Name |\n|---|---|\n"+"".join(f"| `highlight-{a}.png` | {b} |\n" for a,b in HIGH)
    caps="\n\n".join(f"**{a}**\n\n"+block(f"{f}\n\n{e}") for a,f,e in CAPTIONS)
    en+=f"\n## Captions\n\n{caps}\nHashtags:\n\n{block(TAGS)}\n## Rules\n\n- Both languages, every time. Persian on the glass side, English on the graphite side.\n- Keep the line in the middle and leaning 14°.\n- Orange only for the tile that is moving. Never white text on it.\n- Dark text on the pale lower part of Glass, white text on the blue upper part.\n\nTo change a picture, edit [`brand/src/social.py`](../src/social.py) and run `python brand/src/social.py`. For the texts, use [`social_text.py`](../src/social_text.py).\n"
    pe="<div dir=\"rtl\">\n\n# دسک‌چین توی شبکه‌های اجتماعی\n\n[English](README.md) | فارسی\n\n![دسک‌چین](link-preview.png)\n\nهر عکس یه صحنه‌ست با دو تم: چپ گرافیتی با متن انگلیسی، راست شیشه‌ای با متن فارسی. خط وسط مثل کاشی نارنجی ۱۴ درجه کج شده.\n\n## عکس‌ها\n\n| فایل | کاربرد |\n|---|---|\n"
    pe+="".join(f"| `{a}` | {c} |\n" for a,_,c in FILES)+"\n## بیوها\n\nهمون‌طور که هستن کپیشون کن. هر دو زبان توی سقف هر شبکه جا می‌شن.\n\n"+"".join(f"**{f}** ({L(t)} از {n} کاراکتر)\n".translate(fa)+f"\n{block(t)}\n" for e,f,n,t in BIOS)
    pe+=f"**لینک:** `{LINK}`\n\nتا وقتی ریپازیتوری عمومی نشه، برای بقیه باز نمی‌شه.\n\n## هایلایت‌ها\n\n| کاور | اسم |\n|---|---|\n"+"".join(f"| `highlight-{a}.png` | {b} |\n" for a,b in HIGH)
    pe+=f"\n## کپشن‌ها\n\n{caps}\nهشتگ‌ها:\n\n{block(TAGS)}\n## قانون‌ها\n\n- همیشه هر دو زبان. فارسی سمت شیشه‌ای، انگلیسی سمت گرافیتی.\n- خط همیشه وسطه و ۱۴ درجه کج.\n- نارنجی فقط برای کاشی‌ای که داره جابه‌جا می‌شه. روش متن سفید نذار.\n- روی پایین روشن شیشه‌ای متن تیره، روی بالای آبیش متن سفید.\n\nبرای عوض کردن عکس‌ها [`brand/src/social.py`](../src/social.py) رو ویرایش کن و `python brand/src/social.py` رو بزن. متن‌ها توی [`social_text.py`](../src/social_text.py) هستن.\n\n</div>\n"
    (O/"README.md").write_text(en,encoding="utf-8",newline="\n"); (O/"README.fa.md").write_text(pe,encoding="utf-8",newline="\n")
    for e,_,n,t in BIOS: print(f"{e:32}{len(t):5} of {n}")
if __name__=="__main__": main()
