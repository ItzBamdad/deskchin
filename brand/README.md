# Deskchin brand guide

English | [فارسی](README.fa.md)

## Name

**Deskchin** joins *desk* with the Persian **chin** (چین), from *chidan*, "to arrange". It plays on **dastchin** (دستچین), Persian for "hand-picked".

- English: **Deskchin**, said **desk-cheen**
- Persian: **دسک‌چین**, always with the zero-width non-joiner
- Not: DeskChin, Desk Chin, deskchin at the start of a sentence

## Tagline

| | English | فارسی |
|---|---|---|
| Main | **Every icon in its place.** | **هر آیکون، سر جاش.** |
| Supporting | You pick the layout. Deskchin does the arranging. | تو مدلش رو انتخاب کن، چیدنش با دسک‌چین. |

## Descriptions

**One line:** Deskchin arranges your Windows desktop icons in the layout you pick.

**Short:** Pick a layout. Deskchin recognises your apps, groups them, and puts every icon in its place. It can also redraw your icons in glass or graphite. Changed your mind? One click puts everything back.

**Long:** Desktops fill up, and tidying them by hand takes patience. Deskchin starts by showing you layouts: columns, groups, four zones, minimal, dock or shapes. Pick one and preview it on your own desktop. Once you approve it, your icons are arranged. It has two themes: Glass for light and Graphite for dark. It is free, open source and released under the MIT licence.

**GitHub About:** Arrange your Windows desktop icons in the layout you pick, in Glass or Graphite. | چیدن آیکون‌های دسکتاپ ویندوز با مدل دلخواه تو

**Topics:** `windows` `desktop` `desktop-icons` `desktop-organizer` `icon-theme` `csharp` `dotnet` `wpf` `persian` `rtl`

## Four promises

1. **It shows you first.** No icon moves without a preview.
2. **There is always a way back.** Your previous layout and icons are saved.
3. **It leaves your files alone.** Only icon positions and looks change.
4. **Nothing leaves your PC.** All the work happens on your computer.

## Voice

Friendly, short and clear: a friend who tidies your desktop without giving a speech.

| Say | Don't say |
|---|---|
| 19 icons arranged. | Operation completed successfully! |
| Changing 9 of these icons needs admin access. | Error 0x80070005 |
| Put back | Cancel operation and restore configuration |

Button names never change: **Arrange**, **Put back**, **Preview**.
Theme names never change: **Glass**, **Graphite**.

## Logo

Three icons are in place and the fourth is on its way. The same orange tile sits in the name: the dot of the *i* and the dot of the Persian *ن*.

| File | Use |
|---|---|
| `logo/mark-glass.svg` | Light theme, the default |
| `logo/mark-graphite.svg` | Dark theme |
| `logo/mark-*-small.svg` | 32 px and below |
| `logo/lockup-en-*.svg`, `logo/lockup-fa-*.svg` | Mark with the name |
| `logo/mark-mono-*.svg` | One-colour printing |
| `icons/*.ico` | Windows icon, 16 to 256 px |

- Clear space: one tile, a quarter of the mark's width, on every side.
- Smallest size: 16 px for the mark, 120 px for the mark with the name.
- The orange tile always leans 14°. Don't rotate or stretch the logo, or recolour its tiles.

## Colour

| Glass | | Graphite | |
|---|---|---|---|
| Before dawn | `#1D3F9E` | Smoke | `#43464F` |
| Sky | `#5C8CF0` | Graphite | `#1F2126` |
| Sunrise | `#FFB27A` | Charcoal | `#0D0E11` |
| Surface | `#F3F7FD` | Surface | `#15161A` |
| Text | `#1B2440` | Text | `#F2F3F5` |
| Quiet text | `#4A5675` | Quiet text | `#A3A8B3` |
| Arranging orange | `#FF6A1F` | Arranging orange | `#FF7A33` |

Orange means one thing: the item being moved, or the button that moves it. Never put white text on it, the contrast is too low. Use the dark text colour.

## Social media

Profile picture, banners, posts, bios and captions are in [`social/`](social/README.md). Every picture is half Graphite, half Glass, cut by a line that leans 14° like the orange tile.

## Type

| | Headings | Interface text |
|---|---|---|
| English | Space Grotesk SemiBold | Inter |
| فارسی | Anjoman Max, weight 850 | Anjoman Max, weight 420 to 600 |

Anjoman Max is a commercial font, so its files are not in this repository. Builds made without it fall back to Vazirmatn.
