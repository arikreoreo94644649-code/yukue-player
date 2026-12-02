# Yukue Player

A local music player for Windows with a neon "holo" look.
Desktop version of [Yukue Player](https://yukueplayer.com).

## Features

- Plays music files from a folder you choose (MP3, FLAC, WAV, OGG, M4A, AAC, WMA, AIFF, APE, Opus)
- Song list, albums and playlists with album art
- Shuffle and repeat modes, sleep timer
- 15-band equalizer
- Off-vocal (karaoke) mode that reduces center-panned vocals
- Optional Discord Rich Presence (shows the current song on your Discord profile; off by default)
- Download a music file from a direct URL entered by the user
- Adjustable font size, button size and album art size

## Download

Download `YukuePlayer.exe` from the [Releases](https://github.com/arikreoreo94644649-code/yukue-player/releases) page.
It is a single portable executable for 64-bit Windows 10 / 11 and does not need to be installed.

Settings and playlists are stored in `%LOCALAPPDATA%\YukuePlayer`.
To uninstall, delete `YukuePlayer.exe` and that folder.

## Build

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```powershell
dotnet publish YukuePlayerDesktop.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o out
```

Release binaries are built by GitHub Actions from this repository ([workflow](.github/workflows/build.yml)).

## Third-party components

| Component | License |
|---|---|
| [NAudio](https://github.com/naudio/NAudio) | MIT |
| [TagLibSharp](https://github.com/mono/taglib-sharp) | LGPL-2.1 |
| [DiscordRichPresence](https://github.com/Lachee/discord-rpc-csharp) | MIT |
| [Newtonsoft.Json](https://github.com/JamesNK/Newtonsoft.Json) | MIT |
| [.NET runtime](https://github.com/dotnet/runtime) (bundled in the single-file exe) | MIT |

## Privacy policy

This program will not transfer any information to other networked systems unless specifically requested by the user or the person installing or operating it.

- Your music files, library, playlists and settings stay on your PC.
- **Discord Rich Presence** is off by default. Only when you turn it on in the settings, the title and
  artist of the song being played are sent to the Discord app running on your PC, which shows them on your
  Discord profile according to Discord's own privacy policy. Turn it off at any time in the settings.
- **Download** connects only to the URL you enter and saves the file to `%LOCALAPPDATA%\YukuePlayer\downloads`.

## Code signing policy

Free code signing provided by [SignPath.io](https://about.signpath.io), certificate by [SignPath Foundation](https://signpath.org)

- Committers and reviewers: [arikreoreo94644649-code](https://github.com/arikreoreo94644649-code)
- Approvers: [arikreoreo94644649-code](https://github.com/arikreoreo94644649-code)

Every release is built from this repository by GitHub Actions on GitHub-hosted runners,
and every signing request is approved manually by an approver.

## License

[MIT](LICENSE)
