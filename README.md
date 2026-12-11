# PlaylistManager for Beat Saber 1.40.8

A fork of [Kuurama/PlaylistManager](https://github.com/Kuurama/PlaylistManager), based on its `1.40.2` branch and adapted for Beat Saber 1.40.8. The original project is [rithik-b/PlaylistManager](https://github.com/rithik-b/PlaylistManager).

## Features

- Browse, create, edit, organize and download playlists, including folders in the playlist grid.
- Configure the number of playlist columns. A smaller column count enables vertical scrolling for larger collections.
- **Sync** retrieves the latest version of a playlist from its sync URL.
- **Publish** creates or updates a BeatLeader playlist using the existing BeatLeader login.

The 1.40.8 build compiled against a modded game installation. Playlist navigation and BeatLeader actions have not been independently verified in game.

## Build

Install the dependencies listed in `PlaylistManager/manifest.json` into a Beat Saber 1.40.8 installation. With a .NET SDK installed, build using PowerShell:

```powershell
dotnet build PlaylistManager/PlaylistManager.csproj -c Release "-p:BeatSaberDir=C:\path\to\Beat Saber" -p:DisableCopyToGame=true -p:DisableZipRelease=true
```

The DLL is written to `PlaylistManager/bin/Release/netstandard2.1/`. For a prebuilt version, see the [GitHub releases](https://github.com/mxrnyx/PlaylistManager/releases).

## Credits and license

PlaylistManager was created by PixelBoom and contributors. This fork builds on Kuurama's work; see the original [usage guide](https://github.com/rithik-b/PlaylistManager/blob/master/Guides/GettingStarted.md) and [GPL-3.0 license](LICENSE).