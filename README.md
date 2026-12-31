![OrbitDock, a desktop dock for Windows](docs/images/orbitdock.svg)

<p align="center">
  <strong>Windows x64</strong> &nbsp; · &nbsp; C# and WPF &nbsp; · &nbsp; .NET Framework 4.8 &nbsp; · &nbsp; Preview
</p>
<p align="center">
  <a href="docs/guide.md">User guide</a> &nbsp; / &nbsp;
  <a href="docs/build.md">Build and test</a> &nbsp; / &nbsp;
  <a href="docs/compatibility.md">RocketDock compatibility</a>
</p>

OrbitDock puts desktop programs, installed Microsoft Store apps, files and folders on one animated strip along any edge of your screen. Start with five Windows shortcuts or bring over your existing RocketDock shortcuts on first launch.

**Choose English, Russian or Ukrainian in General settings.** The [user guide](docs/guide.md) maps English instructions to the labels you will see.

## Get started

On 64-bit Windows with .NET Framework 4.8, download the [source ZIP](https://github.com/kudokuna/OrbitDock/archive/refs/heads/main.zip), extract it and open PowerShell in the folder containing `src`.

```powershell
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\src\build.ps1
.\OrbitDock.exe
```

Keep `Picker.exe` next to `OrbitDock.exe`. Right-click the dock to open settings, or drag a shortcut onto **+**. No administrator access is needed for normal use.

### A fresh layout

<p align="center"><img src="docs/images/starter.png" width="520" alt="The five default Windows shortcuts and the add button"></p>

A fresh profile starts with **This PC, Documents, Downloads, Windows Settings and Recycle Bin**. The plus button opens the add menu. To skip RocketDock import on first launch, run `OrbitDock.exe /clean`. Existing profiles always take precedence.

## Five ways to work with the dock

| Feature | Try it |
| --- | --- |
| Store picker | Pin Calculator or another installed packaged app without finding an executable. |
| Quick search | Filter pinned items by name or path and press Enter to launch. |
| Layout profiles | Save a set of shortcuts for work, then switch to another for games. |
| Undo | Recover a removed shortcut or reverse a reorder in the current session. |
| Day and night themes | Choose a second theme and the hours when it takes over. |

## Make it yours

Choose from eight built-in themes or load compatible skins from a local RocketDock installation. Set the monitor and edge, adjust spacing, choose a zoom effect and tune auto-hide timing. The caption editor previews the font, outline and shadow together.

| Graphite | Chrome |
| :---: | :---: |
| ![Graphite theme](docs/images/graphite.png) | ![Chrome theme](docs/images/chrome.png) |
| **Midnight Glass** | **Walnut** |
| ![Midnight Glass theme](docs/images/midnight.png) | ![Walnut theme](docs/images/walnut.png) |

<p align="center"><img src="docs/images/captions.png" width="590" alt="OrbitDock caption settings with live preview, font, color controls and opacity sliders"></p>

## Project status

This is an independent preview inspired by RocketDock. Classic skins, icons and third-party plug-ins are not distributed here. See [compatibility and limitations](docs/compatibility.md) before moving an existing setup.

Found a bug? [Open an issue](https://github.com/kudokuna/OrbitDock/issues/new) with the Windows version, screen scaling, dock edge and steps to reproduce. Remove private paths, arguments and account details from screenshots and logs.
