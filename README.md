<h1 align="center">GlassBar-TbG</h1>

<p align="center">
  <b>Group your shortcuts (apps, folders, websites, game launchers) behind a single icon in the Windows taskbar.</b><br/>
  <a href="https://github.com/Andre-CD16/GlassBar-TbG/releases/latest">Download the latest version</a>
</p>

<p align="center">
  <a href="https://github.com/Andre-CD16/GlassBar-TbG/releases"><img alt="Latest version" src="https://img.shields.io/github/v/release/Andre-CD16/GlassBar-TbG?style=for-the-badge" height="20"/></a>
  <a href="LICENSE"><img alt="License" src="https://img.shields.io/github/license/Andre-CD16/GlassBar-TbG?style=for-the-badge" height="20"/></a>
</p>

GlassBar-TbG is a lightweight Windows utility based on **Taskbar Groups**. Click a group in the taskbar and a small window opens with all its shortcuts. No more cluttered desktop or taskbar.

<p align="center">
  <img src="docs/images/groupe-ouvert.png" alt="Group opened from the taskbar" width="460"/>
</p>

## Screenshots

| Main window | New group |
|---|---|
| ![Main window](docs/images/fenetre-principale.png) | ![New group](docs/images/creation-groupe.png) |

| Group editor | Group icons |
|---|---|
| ![Group editor](docs/images/editeur.png) | ![Group icons](docs/images/editeur-02.png) |

| Appearance | Color picker |
|---|---|
| ![Appearance](docs/images/apparence.png) | ![Color picker](docs/images/couleur.png) |

## Features

- **Groups of shortcuts** pinned to the taskbar: programs, folders, files, websites, game launchers.
- **HD icons** (256 px) extracted from programs, with an automatic icon cache refresh.
- **Windows theme style**: blurred Acrylic background that follows the light / dark Windows theme, with rounded corners.
- **Modern interface** for the main window and the group editor, in light and dark mode.
- **18 built-in group symbols** (games, launchers, web, code, music…) in 4 shapes, or import your own image.
- **Your color**: pick an accent color (or any custom color, with favorites); the logo and group icons follow it.
- **Auto close**: a group opened by mistake closes by itself when the mouse stays away (off / 3 s / 5 s / 10 s).
- **6 languages**: English, French, Spanish, Portuguese, German, Italian (detected from Windows).
- **Portable mode** and **update check** on this repository.

## Installation

1. Download `GlassBar-TbG.zip` from the [latest release](https://github.com/Andre-CD16/GlassBar-TbG/releases/latest).
2. Right-click the zip → **Properties** → check **Unblock**, then extract it to a folder you will keep (for example `C:\Programs\GlassBar-TbG`).
3. Run `GlassBar-TbG.exe`.
4. Create a group, then click **Add to desktop** on its card. Right-click the shortcut on the desktop → **Show more options** → **Pin to taskbar** (Windows does not allow apps to pin themselves).

> The program is not digitally signed, so Windows SmartScreen may show a warning the first time: click **More info** → **Run anyway**.

Requirements: Windows 10 or 11, .NET Framework 4.7.2 (included in Windows).

## Building from source

1. Install **Visual Studio Community** with the **.NET desktop development** workload.
2. Clone this repository and open `TaskbarGroups.sln`.
3. Build once in **Debug** (`Ctrl + Shift + B`), then in **Release** if you want the release version.
4. The program is created in `main\bin\<Debug|Release>\GlassBar-TbG.exe`.

Translations are plain text files in `Shared/Languages` (`Lang_xx.txt`, one `key = value` per line).

## Credits

- Based on [Taskbar Groups](https://github.com/tjackenpacken/taskbar-groups) by Jack Schierbeck and the [fork by PikeNote](https://github.com/PikeNote/taskbar-groups-pike-beta) (MIT License).
- Group symbols adapted from [Lucide](https://lucide.dev) (ISC License).
- See [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) for details.

## License

MIT License, see [LICENSE](LICENSE).

---

### En français

GlassBar-TbG regroupe tes raccourcis (logiciels, dossiers, sites web, launchers de jeux) derrière une seule icône de la barre des tâches Windows. Télécharge la [dernière version](https://github.com/Andre-CD16/GlassBar-TbG/releases/latest), extrais le zip, lance `GlassBar-TbG.exe`, crée un groupe puis clique sur **Ajouter au bureau** et épingle le raccourci à la barre des tâches.
