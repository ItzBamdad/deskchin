<picture>
  <source media="(prefers-color-scheme: dark)" srcset="brand/github/readme-graphite.png">
  <img alt="Deskchin | دسک‌چین" src="brand/github/readme-glass.png">
</picture>

English | [فارسی](README.fa.md)

# Deskchin

**Every icon in its place.**

Deskchin arranges your Windows desktop icons in the layout you pick. Free, open source, and said "desk-cheen".

> **Early version.** It runs, but there is no release to download yet. You can build it yourself, see below.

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

## Requirements

Windows 10 (1809 or later) or Windows 11.

## Good to know

- Glass and Graphite icons are drawn over your wallpaper. If you change the wallpaper, Deskchin offers to redraw them.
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

## Build it

You need the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) on Windows.

```powershell
dotnet run --project src/Deskchin.App
dotnet test --filter "Needs!=Desktop"
```

Settings, saved layouts and original icons are kept in `%LOCALAPPDATA%\Deskchin`.

## Project

| Folder | What is inside |
|---|---|
| [`src/Deskchin.Core`](src/Deskchin.Core) | Layouts, icon recognition, history |
| [`src/Deskchin.Render`](src/Deskchin.Render) | Glass and Graphite icon drawing |
| [`src/Deskchin.Shell`](src/Deskchin.Shell) | Everything that talks to Windows |
| [`src/Deskchin.App`](src/Deskchin.App) | The interface |
| [`src/Deskchin.Setup`](src/Deskchin.Setup) | The Windows installer |
| [`brand/`](brand/README.md) | Logo, colours, type, voice |
| [`docs/`](docs/superpowers/specs/2026-12-14-deskchin-design.md) | Design of the app |
| [`spikes/`](spikes/icon-themes) | The icon rendering experiment |

## Licence

[MIT](LICENSE) © 2026 ItzBamdad. Space Grotesk, Inter and Vazirmatn are under the [SIL Open Font License](assets/fonts). The Persian interface is designed for Anjoman Max, a commercial font that is not included here, so builds from this repository use Vazirmatn instead.
