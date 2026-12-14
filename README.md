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

- **Pick a layout first:** columns, groups, four zones, minimal, dock, frame, circle or heart.
- **Know your apps:** it recognises browsers, chat apps, games, work tools and files, and groups them.
- **Show before it moves:** you see the result before any icon changes place.
- **Put everything back:** your previous arrangement is saved every time.
- **Keep or correct:** click an icon to pin it where it is, or right-click to move it to another group.
- **Two looks:** Glass for light and Graphite for dark. It can redraw your desktop icons to match.
- **Two languages:** Persian and English, with one click between them.
- **Stay on your PC:** nothing is uploaded, and your files are never moved.

## Requirements

Windows 10 (1809 or later) or Windows 11.

## Good to know

- Glass and Graphite icons are drawn over your wallpaper. If you change the wallpaper, Deskchin offers to redraw them.
- Shortcuts shared by everyone on the PC need admin access once. Say no and they simply stay as they are.
- Ordinary files and folders keep their icons, and Windows' small shortcut arrow stays.
- Only icons on the main monitor are arranged.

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
| [`brand/`](brand/README.md) | Logo, colours, type, voice |
| [`docs/`](docs/superpowers/specs/2026-12-14-deskchin-design.md) | Design of the app |
| [`spikes/`](spikes/icon-themes) | The icon rendering experiment |

## Licence

[MIT](LICENSE) © 2026 ItzBamdad. Space Grotesk, Inter and Vazirmatn are under the [SIL Open Font License](assets/fonts). The Persian interface is designed for Anjoman Max, a commercial font that is not included here, so builds from this repository use Vazirmatn instead.
