<div align="center">

# MemeDeck

![Windows x64](https://img.shields.io/badge/Windows-x64-5865F2?style=flat-square)
![.NET Framework](https://img.shields.io/badge/.NET_Framework-4.8-7355CC?style=flat-square)
[![MIT](https://img.shields.io/badge/license-MIT-32B48B?style=flat-square)](LICENSE)
[![Windows build](https://github.com/IvanSV6/MemeDeck/actions/workflows/build.yml/badge.svg?branch=main)](https://github.com/IvanSV6/MemeDeck/actions/workflows/build.yml)

**A Windows soundboard for Discord voice chats**

[Русский](README.md) · [Install](#install) · [Shortcuts](#shortcuts) · [Build](#build) · [Changelog](CHANGELOG.md)

</div>

![MemeDeck and six demo sounds](docs/screenshots/deck.png)

Play a sound from a game or another window while talking. MemeDeck filters the microphone with RNNoise, mixes in your files and sends the result to Discord through VB-CABLE. Voice and file levels have separate controls. Local file monitoring is optional. The interface is in Russian.

## Install

1. Download `MemeDeck-v1.0.0-win-x64.zip` from [Releases](https://github.com/IvanSV6/MemeDeck/releases/latest), or [build it locally](#build).
2. Extract the entire ZIP to a permanent folder on Windows 10 or 11 x64 with .NET Framework 4.8. Keep `rnnoise.dll` beside `MemeDeck.exe`.
3. Run the application, select headphones under **Вывод звука** and click **Пинг**. Local playback works without VB-CABLE.

Six original chimes are included. Choose any of the four tabs and drop WAV, MP3 or M4A files onto it. Search filters the current tab. Keep the files in place because the library stores paths. Additional formats depend on installed Windows codecs.

## Route audio to Discord

Install [VB-CABLE from VB-Audio](https://vb-audio.com/Cable/) between calls and restart Windows.

| Application | Input | Output |
| --- | --- | --- |
| Windows | Physical microphone | Headphones |
| MemeDeck | Physical microphone | Headphones for monitoring. The mix goes to CABLE Input automatically |
| Discord → Voice & Video | **CABLE Output** | Headphones |

Click **Включить передачу** to transmit. Start at low volume and use the Discord microphone test. If music cuts out, disable Discord noise suppression and keep RNNoise on in MemeDeck. With push-to-talk, hold the talk key during playback.

**Стоп** stops the file only. To stop sending microphone audio, click **Отключить передачу**. Switch Discord back to your physical microphone when quitting.

## Shortcuts

Right-click a card, choose **Назначить клавишу**, press your shortcut and save. **Настройки → Горячие клавиши** lists bindings across all packs. Bindings follow file paths and stay active in the tray.

- Hold the context menu key and press a number to assign Menu + 1, Menu + 2 and similar chords. Use Shift + F10 for the context menu while Menu is bound.
- Use **Проверить Fn** to test Fn. Some keyboards handle it in firmware.
- Press Esc inside the application or bind a global stop shortcut.

## Startup and privacy

![MemeDeck settings](docs/screenshots/settings.png)

Startup at sign-in and automatic transmission are both off by default. Select your devices before enabling automatic transmission. If a saved device is missing, MemeDeck retries for about 30 seconds and leaves transmission off. Closing the window normally keeps the app running. Choose **Выход** in the tray to quit.

Before moving an existing installation, disable its startup shortcut. The app reads previous lists, levels and bindings from `%LOCALAPPDATA%\MemeDeck`. Select devices and save settings again if an older profile lacks endpoint IDs. Keep audio paths unchanged to preserve shortcuts.

Menu bindings use a keyboard hook while assigned. Shortcuts are stored locally. The app does not record keystroke history or require a Discord token.

## Troubleshooting

| Symptom | Check |
| --- | --- |
| Only local playback | Enable transmission, check CABLE Output in Discord and hold push-to-talk if enabled |
| Echo or desktop audio | Use headphones as the output in Windows and Discord |
| Shortcut in use | Release it in the other app or choose a new combination |
| Device missing | Reconnect it, restart MemeDeck and save the selection |
| Playback error | Check the file path and try mono or stereo PCM WAV |

## Build

Run PowerShell at the repository root on Windows x64 with .NET Framework 4.8.

```powershell
.\scripts\build.ps1
```

The script restores pinned NuGet packages, verifies SHA-256 hashes, compiles with Windows MSBuild and runs isolated smoke tests. The ZIP and checksum appear in `dist`. Add `-Screenshots` to refresh the preview images. Open `MemeDeck.sln` in Visual Studio after restoring dependencies.

[GitHub Actions](.github/workflows/build.yml) checks main and pull requests. Pushing a version tag such as `v1.0.0` that matches the executable creates a release with the ZIP and checksum.

## License

Code and demo sounds use the [MIT license](LICENSE). See [third-party notices](THIRD-PARTY-NOTICES.md) for dependency terms. VB-CABLE and third-party recordings are distributed separately. MemeDeck is an independent project.
