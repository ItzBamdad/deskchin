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

## Classifier
Each icon gets one category: system, browser, chat, media, games, creative, development, office, tools, folders, files, other. Evidence, strongest first: system item, file type, executable name, Start menu path and publisher, words in the name. The user can correct a category and the correction is remembered.

## Layouts
Input: icons with categories, grid (work area, cell size), options. Output: one free cell per icon.
1. **Columns**: left to right, grouped by category.
2. **Groups**: each category in its own block with gaps between.
3. **Four zones**: everyday apps top left, chat top right, files bottom left, the rest bottom right.
4. **Minimal**: a single centred row or the fewest rows that fit.
5. **Dock**: centred along the bottom.
6. **Frame**: around the edges, leaving the wallpaper clear.
7. **Circle** and **Heart**: shapes, off the grid.
Rules for every layout: no two icons overlap, all icons stay inside the work area, same input gives the same output. Pinned icons never move.

## Icon restyling
- Extract 256 px artwork, separate the symbol from its plate, draw it on a glass tile with the wallpaper behind it. Proven in `spikes/icon-themes`.
- Shortcuts: change the icon location in the `.lnk`. Recycle Bin: per-user registry value. Ordinary files: left alone, because Windows sets their icon per file type.
- Shortcuts in the shared Public desktop need admin: ask once, change all together, and explain why. If refused, do the rest.
- Originals are written to disk **before** the first change. "Put back" restores them exactly.
- Wallpaper or positions changed: offer to redraw.

## Errors
Explorer not responding, a locked shortcut or a missing icon skips that item and is reported in plain words. A failed arrange puts the snapshot back.

## Testing
Unit tests for every layout rule and the classifier; round-trip tests for snapshots and shortcut restore on throwaway files; manual check on the real desktop only with the owner's OK.

## Builder's calls
- First version arranges the primary monitor; icons on other monitors stay where they are.
- The app opens in Persian when Windows is in Persian, otherwise in English. One click switches.
- Circle and Heart need Windows' "Align icons to grid" off. The app turns it off for those two, says so, and "Put back" restores it. "Auto arrange" is handled the same way for every layout.
- No background process. Deskchin checks the wallpaper when it opens and offers a redraw; an automatic redraw can come later.
- Folders keep their icons in the first version, because changing them means writing a file inside the folder.
