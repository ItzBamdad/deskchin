<picture>
  <source media="(prefers-color-scheme: dark)" srcset="brand/github/readme-graphite.webp">
  <img alt="Deskchin | دسک‌چین" src="brand/github/readme-glass.webp">
</picture>

English | [فارسی](README.fa.md)

# Deskchin

**Every icon in its place.**

Deskchin arranges your Windows desktop icons in the layout you pick. Free, open source, and said "desk-cheen".

**[Download Deskchin](https://github.com/ItzBamdad/deskchin/releases/latest)** for Windows, macOS or Linux.

![Picking the three-sided layout, switching the icons to Glass and then Graphite, and pressing Arrange](docs/pictures/demo-en.webp)

> **Early version.** Windows is the main version; [macOS and Linux](#macos-and-linux) are experimental.

## What it does

- **Pick a layout first:** columns, three sides, rows, groups, four zones, minimal, dock, frame, circle or heart.
- **Use every monitor:** layouts for two and three monitors, such as one column on each far edge with a dock in between.
- **Make your own layout:** draw areas on a picture of your desktop and choose what goes in each one.
- **Know your apps and files:** it recognises engineering, social, work, games, documents, pictures and more.
- **Group them your way:** make your own groups, drag icons between them, choose their order, or put every PDF in one group.
- **Show before it moves:** you see the result before any icon changes place.
- **Put everything back:** your previous arrangement is saved every time.
- **Keep what you like:** click an icon in the preview to pin it where it is.
- **Two looks:** Glass for light and Graphite for dark. It can redraw your desktop icons to match.
- **Two languages:** Persian and English, with one click between them.
- **Stay on your PC:** nothing is uploaded, and your files are never moved.

## Screenshots

The pictures use a made-up desktop.

| | |
|---|---|
| ![Ten layouts drawn on the user's own wallpaper](docs/pictures/layouts-en.webp) | ![Preview of the frame layout with Graphite icons](docs/pictures/preview-graphite-en.webp) |
| Pick a layout | See the result first, here with Graphite icons |
| ![Three areas drawn on the desktop picture](docs/pictures/own-layout-en.webp) | ![Apps and files sorted into groups](docs/pictures/groups-en.webp) |
| Draw your own layout | Change the groups |

## Requirements

- **Windows:** Windows 10 (1809 or later) or Windows 11.
- **macOS, experimental:** macOS 12 or later, on Apple silicon or Intel. Tried on macOS 26 only.
- **Linux, experimental:** Ubuntu's own desktop (24.04 and 26.04, with its Desktop Icons extension on), or KDE Plasma 5.27 or 6. Other desktops, such as Xfce and Cinnamon, do not work yet.

## Good to know

- Glass and Graphite icons are drawn over your wallpaper. If you change the wallpaper, Deskchin offers to redraw them.
- Changed the display scaling in Windows? Sign out and in once before you redraw the icons. Until then Windows itself keeps showing icons at the old size.
- Shortcuts shared by everyone on the PC need admin access once. Say no and they simply stay as they are.
- Ordinary files and folders keep their icons, and Windows' small shortcut arrow stays.
- Restyled icons change on the desktop only. Start and the taskbar keep the original ones, unless your desktop icons are set to a size as small as the taskbar's.
- You can look at two- and three-monitor layouts with one monitor connected, and arrange once the others are plugged in.
- Support for several monitors is new. It is covered by automatic tests but has not been tried on many real setups, so [reports](https://github.com/ItzBamdad/deskchin/issues) are welcome.

## Installer

The Windows installer needs no admin rights and no internet. It speaks Persian and English: the button you press sets the language.

| File | For |
|---|---|
| `Deskchin-0.1.0-windows.exe` | Every PC. It picks the right build by itself. |
| `Deskchin-0.1.0-windows-x64.exe` | Most PCs (64-bit Intel and AMD) |
| `Deskchin-0.1.0-windows-arm64.exe` | PCs with a Snapdragon or another ARM processor |
| `Deskchin-0.1.0-windows-x86.exe` | 32-bit Windows 10 |

- The files are not signed yet, so Windows may show "Windows protected your PC". Choose **More info**, then **Run anyway**.
- Remove it from Windows Settings, under Apps. Icons it redrew get their own look back first.
- For scripts: `--silent`, `--lang=en` or `--lang=fa`, `--dir="C:\Some folder\Deskchin"`, `--no-desktop-icon`.

To make the files yourself, run `powershell -File packaging\windows.ps1`. They land in `dist`.

## macOS and Linux

The same layouts, groups, preview, "Put back", themes and languages. These versions are tested automatically on real macOS, Ubuntu and KDE machines in the cloud: Deskchin moves the icons, a screenshot shows where they landed, and everything is put back. Linux is tested in English and in Persian. **Nobody has used them day to day yet.**

**Opening it on a Mac.** The app has no Apple signature yet, so macOS blocks it the first time. Try to open it once, then go to System Settings, Privacy & Security, and choose **Open Anyway**. When macOS asks whether Deskchin may control Finder, choose **Allow**. That is how it moves your icons.

**Installing on Ubuntu or Debian.** `sudo apt install ./deskchin_0.1.0_amd64.deb`. For other systems, unpack the `.tar.gz` and run `Deskchin`.

What to know:

- **Mac with sorting or Stacks on:** Finder has to start again to turn them off, so its open windows close. "Put back" turns them on again.
- **Glass and Graphite icons:** on a Mac only aliases change, on Linux only launchers. Files, folders and apps keep their icons.
- **Linux keeps icons on a grid:** Circle and Heart come out a little stepped.
- **Dock and panel icons** stay as they are.

Not tried yet:

- a Mac with several monitors, a Retina screen, or any macOS before 26
- Deskchin on an Intel Mac or an ARM Linux PC (the files are built, not opened)
- several monitors on KDE, where Deskchin only arranges the monitor that holds the icons
- display scaling on Linux, and Linux other than Ubuntu

If you try one of these, a [report](https://github.com/ItzBamdad/deskchin/issues) helps a lot.

## Build it

You need the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) on Windows.

```powershell
dotnet run --project src/Deskchin.App
dotnet test --filter "Needs!=Desktop"
```

On macOS and Linux, run the other interface. The second command makes a disk image on a Mac, the third a `.deb` and a `.tar.gz` on Ubuntu. They land in `dist`.

```bash
dotnet run --project src/Deskchin.Ui
bash packaging/mac.sh arm64      # or x64
bash packaging/linux.sh x64      # or arm64
```

Settings, saved layouts and original icons are kept in `%LOCALAPPDATA%\Deskchin`, on a Mac in `~/Library/Application Support/Deskchin`, and on Linux in `~/.local/share/Deskchin`.

## Project

| Folder | What is inside |
|---|---|
| [`src/Deskchin.Core`](src/Deskchin.Core) | Layouts, icon recognition, history |
| [`src/Deskchin.Render`](src/Deskchin.Render) | Glass and Graphite icon drawing |
| [`src/Deskchin.Shell`](src/Deskchin.Shell) | Everything that talks to Windows |
| [`src/Deskchin.App`](src/Deskchin.App) | The interface on Windows |
| [`src/Deskchin.Shared`](src/Deskchin.Shared) | What every system shares: texts, settings, arranging and putting back |
| [`src/Deskchin.Platforms`](src/Deskchin.Platforms) | Everything that talks to Finder, Ubuntu and KDE |
| [`src/Deskchin.Ui`](src/Deskchin.Ui) | The interface on macOS and Linux |
| [`src/Deskchin.Setup`](src/Deskchin.Setup) | The Windows installer |
| [`packaging/`](packaging) | Scripts that make the files to install |
| [`tests/Deskchin.Demo`](tests/Deskchin.Demo) | Takes the pictures on this page |
| [`brand/`](brand/README.md) | Logo, colours, type, voice |
| [`docs/`](docs/superpowers/specs/2026-12-14-deskchin-design.md) | Design of the app |
| [`spikes/`](spikes/icon-themes) | The icon rendering experiment |

## Licence

[MIT](LICENSE) © 2026 ItzBamdad. Space Grotesk, Inter and Vazirmatn are under the [SIL Open Font License](assets/fonts). The Persian interface is designed for Anjoman Max, a commercial font that is not included here, so builds from this repository use Vazirmatn instead.
