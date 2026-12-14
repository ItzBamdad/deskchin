# Deskchin: design

## Why
Desktops get messy and tidying them by hand is tedious. The owner wants an app where you **pick a layout first, then the app works out where each icon belongs**. It should look good enough to show off, feel Iranian, and work for people everywhere.

## Decided by the owner
- Name Deskchin / دسک‌چین, brand as in `brand/`.
- First screen: choose a layout. Arranging comes after.
- Several presets and algorithms; the app decides placement by recognising what each icon is.
- Two themes: Glass (light, default) and Graphite (dark, smoked glass). Switching changes the logo and the taskbar icon.
- Optional: redraw the user's desktop icons to match the theme.
- Persian UI in Anjoman Max. English UI in an Apple-like design with Space Grotesk and Inter.
- MIT, bilingual repository, private until the owner publishes it.
- Second round: a three-sided layout, layouts for two and three monitors, layouts the user builds, groups the user defines for programs and files, and restyled icons that change on the desktop only.

- Third round: the same app for macOS and Linux. The owner has neither and cannot test them.

## Goals
1. Choose, preview, arrange, put back. Four steps, no manual needed.
2. Never lose the user's arrangement: every run saves a snapshot first.
3. Correct on Windows 10 1809+ and Windows 11, any DPI.

## Non-goals (first version)
Moving or deleting files, fences or boxes drawn on the desktop, cloud sync, replacing Explorer.

## Anti-goals
Moving an icon without a preview. Changing icons with no way back. Sending anything off the PC.

## Parts
| Project | Job | Depends on |
|---|---|---|
| `Deskchin.Core` | Icon model, classifier, layout algorithms, snapshots. Pure logic, no Windows calls | nothing |
| `Deskchin.Shell` | Talks to Explorer: read and set positions, read artwork, change and restore icons, wallpaper, monitors | Core |
| `Deskchin.Render` | Glass and Graphite icon rendering, `.ico` writing | Core |
| `Deskchin.App` | WPF interface, themes, languages | all |
| `Deskchin.Tests` | Tests for Core and Render | Core, Render |

.NET 8, C#, WPF. *(builder's call: the SDK is installed, WPF handles right-to-left text and custom drawing well)*

## macOS and Linux (experimental)
| Project | Job | Depends on |
|---|---|---|
| `Deskchin.Shared` | What every system shares: texts, settings, history, the arrange and put-back steps, and `IDesktop`, the small interface each desktop fills in | Core, Render |
| `Deskchin.Platforms` | `MacDesktop`, `GnomeDesktop`, `KdeDesktop` | Shared |
| `Deskchin.Ui` | The same window in Avalonia | Platforms |
| `Deskchin.LiveCheck` | Arranges a real desktop and compares screenshots. Only starts on a test machine | Platforms |

How each desktop is reached, and what was learned on real machines:
- **Finder** takes positions through AppleScript. It reports its sorting and Stacks as off at once, but the screen follows only after Finder starts again. Deskchin asks it to quit and never forces it, because a forced Finder loses positions. macOS opens a new Finder within half a second, so the process number shows the change. A custom icon is two extended attributes; both are saved first. macOS hands out the old picture for a while, so a custom icon is read from the file itself.
- **Ubuntu** keeps each position as a GIO note on the file, read by the Desktop Icons NG extension. Versions before 50 put the dock's margin on the wrong side in right-to-left languages, so a column ends up under the dock. Deskchin leaves that column empty.
- **KDE Plasma** keeps cells in its own settings, changed through its script language. Names must be spelled exactly as Plasma spells them. In a right-to-left language that Qt is translated to, the whole grid is turned around.

The screenshot has the last word: a desktop can say that it moved an icon and show something else. `live.yml` runs this on macOS 26, Ubuntu 24.04 and 26.04, and Plasma 5.27 and 6, the Linux ones in English and Persian. `package.yml` builds the disk images, `.deb` and `.tar.gz` files and opens one of each on a fresh machine.

Not tried: everyday use by a person, a Mac with several monitors or a Retina screen, macOS before 26, Intel Macs, ARM Linux, scaling on Linux, other distributions. Several monitors on KDE are not supported; only the one that holds the icons is arranged.

## Windows installer

`Deskchin.Setup` is a .NET Framework 4.7.2 program, because every supported Windows already has that, on any processor. The builds sit behind the end of the program file, packed with Windows' own LZMS, with a checksum for each. It installs for one user, keeps a list of the files it wrote and removes only those. An update is unpacked and checked beside the old version before it takes its place. The uninstaller is the same program without builds in it; it first runs `Deskchin.exe --put-icons-back`. The window is black only, like the social media kit, and its row of icons is the progress bar.

## Classifier
Each icon gets one category: system, browser, AI, social and chat, office, coding, engineering, creative, music and video, games, tools, folders, documents, pictures, recordings, project files, archives, other files, other. Evidence, strongest first: system item, file type, executable name, Start menu path and publisher, words in the name. 

Groups build on this. The user can add groups, move icons between groups, send every file of one type to a group, and set the order. An icon moved by hand wins over a file-type rule, which wins over what was recognised. Deleting a group sends its icons back to what was recognised.

## Layouts
Input: icons with categories, grid (work area, cell size), options. Output: one free cell per icon.
1. **Columns**: left to right, grouped by category.
2. **Groups**: each category in its own block with gaps between.
3. **Four zones**: everyday apps top left, chat top right, files bottom left, the rest bottom right.
4. **Minimal**: a single centred row or the fewest rows that fit.
5. **Dock**: centred along the bottom.
6. **Frame**: around the edges, leaving the wallpaper clear.
7. **Circle** and **Heart**: shapes, off the grid.
8. **Three sides**: left and right edges plus a dock at the top.
9. **Rows**: one row per group.

Two or more monitors, from left to right:
- **Three sides**: far left, far right, and the dock split over two monitors or over the middle one.
- **Rows**, **Long dock**, **Big frame**: the single-monitor idea spread over all of them.
- **Clear main screen / Clear centre**: icons only where you do not work.
- **Work and play**, **Apps and files**, **One job each**: each monitor has a purpose.
- **Around the centre**, **Outer edges**, **Along the gap / Beside the centre**: columns where the eye expects them.

**The user's own layouts** are areas on monitors. An area stores its sides as shares of the work area, so it survives another resolution. It names groups, or takes everything that has no area. Icons whose group has no area stay where they are. They are kept in `layouts.json`.

Rules for every layout: no two icons overlap, all icons stay inside the work area, same input gives the same output. Pinned icons never move.

## Icon restyling
- Extract 256 px artwork, separate the symbol from its plate, draw it on a glass tile with the wallpaper behind it. Proven in `spikes/icon-themes`.
- Shortcuts: change the icon location in the `.lnk`. Recycle Bin: per-user registry value. Ordinary files: left alone, because Windows sets their icon per file type.
- Shortcuts in the shared Public desktop need admin: ask once, change all together, and explain why. If refused, do the rest.
- **Only the desktop changes.** Windows uses desktop shortcuts to represent their app, so their icon also appears on the taskbar and in Start. Those places ask for another picture size than the desktop does. The `.ico` therefore holds the new look at the desktop's size and the original artwork at every other size. When desktop icons are as small as the taskbar's, the two cannot differ, and the app says so.
- Originals are written to disk **before** the first change. "Put back" restores them exactly.
- Wallpaper or positions changed: offer to redraw.

## Errors
Explorer not responding, a locked shortcut or a missing icon skips that item and is reported in plain words. A failed arrange puts the snapshot back.

## Testing
Unit tests for every layout rule and the classifier; round-trip tests for snapshots and shortcut restore on throwaway files; manual check on the real desktop only with the owner's OK.

## Builder's calls
- The first screen starts with the number of monitors that are connected. Layouts for more monitors can be looked at on imagined copies of the main one, but not applied.
- Layouts for several monitors follow common advice for such desks (main work in the centre or on the main display, chat and media on one side, reference and files on the other). No source describes icon layouts as such.
- The app opens in Persian when Windows is in Persian, otherwise in English. One click switches.
- Circle and Heart need Windows' "Align icons to grid" off. The app turns it off for those two, says so, and "Put back" restores it. "Auto arrange" is handled the same way for every layout.
- No background process. Deskchin checks the wallpaper when it opens and offers a redraw; an automatic redraw can come later.
- Folders keep their icons in the first version, because changing them means writing a file inside the folder.
