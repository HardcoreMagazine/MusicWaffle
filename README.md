<p align="center">
  <img src="src/MusicWaffle.Desktop/Assets/MusicWaffle-logo-full.png" alt="MusicWaffle logo" width="128" height="128" />
</p>

<h1 align="center">MusicWaffle</h1>

<p align="center">
  A free and open-source, all-in-one music player and library manager for Linux and Windows.
</p>

<p align="center">
  Edit tags, trim, convert and sync lyrics without leaving the player.
  <br/>Easily search and reorganize big local libraries.
</p>

<p align="center">
  No personal data is collected.
</p>

<p align="center">
  <a href="documentation/images/Screenshot_20261206_main.png">
    <img src="documentation/images/Screenshot_20261206_main.png" alt="MusicWaffle playing a track with synced lyrics" width="782" />
  </a>
</p>

## 📥 DOWNLOAD

| Platform       |                  | Status     |
|----------------|------------------|------------|
| Linux 64-bit   | **[Download](https://github.com/HardcoreMagazine/MusicWaffle/releases/latest/download/MusicWaffle_Linux_x64.tar.gz)** | Tested on Kubuntu 26.04 ✅ |
| Windows 64-bit | **[Download](https://github.com/HardcoreMagazine/MusicWaffle/releases/latest/download/MusicWaffle_Win_x64.zip)** | Tested on Windows 10 ✅ |

<details>
<summary><b>Windows: the build is not code-signed (SmartScreen / Smart App Control warning)</b></summary>

> **The Windows build is not code-signed**, because certificates cost money and MusicWaffle is a free software.
> Windows may warn about it or, with Smart App Control on, block it.
>
> SmartScreen may show "Windows protected your PC": click **More info**, then **Run anyway**.
>
> Smart App Control, if it is on, blocks unsigned apps and cannot allow just one: you can turn it off 
> in Windows Security > App & browser control > Smart App Control settings.

</details>

<details>
<summary><b>Linux (64-bit) compatibility</b></summary>

> **Works out of the box** on a regular desktop installation of:
>
> - Ubuntu 22.04 and newer (including flavors, e.g. Kubuntu, Xubuntu, ...), 
>   Debian 12 / 13, Fedora 42 / 43, RHEL / Rocky / AlmaLinux 10, openSUSE Leap 15.6 / 16.
> - Linux Mint 21+, Pop!_OS 22.04+, Arch-based (Arch, Manjaro, EndeavourOS, CachyOS).
>
> Other distributions need glibc 2.35 or newer.
> Any modern desktop environment will do (KDE Plasma, GNOME, Xfce, Cinnamon, ...) with an X11 session or Wayland with XWayland.
> The app is self-contained, so no .NET runtime installation is needed.
>
> A **minimal desktop** installation may be missing these libraries:
> `libX11`, `libXcursor`, `libICE`, `libSM`, `libfontconfig`, `libpulse` (PulseAudio, PipeWire) or `libasound` (ALSA), 
> `libicu` (ICU), `libssl` (OpenSSL 3) and `libgssapi_krb5`, plus the `tzdata` and `ca-certificates` packages.
> Install what is missing with your package manager.
>
> Note: opening a link from the app needs a web browser, which is not part of every minimal desktop installation.
>
> **Older systems** (glibc older than 2.35: Ubuntu 20.04, Debian 11, RHEL / Rocky / AlmaLinux 8 and 9) 
> and **musl-based systems** (Alpine) will need a different setup for the audio libraries of the app. Alternative options:
>
> - Upgrade to a newer release.
> - Run the app in a container of a newer distribution, for example with Distrobox: it shares the display, the sound and the home folder with the host.
> - Build `libminiaudio.so` and `libsoundflow-ffmpeg.so` for that system from the `Native` folder of the [SoundFlow fork](https://github.com/HardcoreMagazine/SoundFlow) 
>   and replace the two files in the app folder. 
>   Builds from other sources are not a replacement: the original SoundFlow libraries need the same glibc, 
>   and its codec library lacks functions the app uses.
>
> **ARM and 32-bit systems** are not supported at the moment. 
> Additional platforms may be added if there is demand: [open an issue](https://github.com/HardcoreMagazine/MusicWaffle/issues) to request one.

</details>

## 🖥️ System Requirements

- **Screen with a resolution of at least 1280 by 720 pixels** (lower resolutions are not supported).
- SSD is **recommended** for large libraries.


## 📸 Screenshots

<p align="center">
  <a href="documentation/images/Screenshot_20261206_search.png">
    <img src="documentation/images/Screenshot_20261206_search.png" alt="Library search with the context menu open on a result" width="391"/>
  </a>
  <a href="documentation/images/Screenshot_20261206_properties.png">
    <img src="documentation/images/Screenshot_20261206_properties.png" alt="Tag editor open in the library while a track plays" width="391"/>
  </a>
</p>

<p align="center">
  <a href="documentation/images/Screenshot_20261206_trimmer.png">
    <img src="documentation/images/Screenshot_20261206_trimmer.png" alt="Audio trimmer" width="391"/>
  </a>
  <a href="documentation/images/Screenshot_20261206_converter.png">
    <img src="documentation/images/Screenshot_20261206_converter.png" alt="Audio converter" width="391"/>
  </a>
</p>


## ✨ Features

### 🔊 Audio Playback

- Plays local audio files: MP3, OGG, WAV, AIFF, AIF, FLAC, OPUS, M4A, MP4, AAC, APE, MKA, WEBM.
- Plays online radio streams (HLS streams, `mms://` addresses are NOT supported).
- Playback queue, repeat and shuffle modes, choice of the output device.
- 10-band equalizer with presets (Rock, Jazz, Bass boost and more!), stereo balance and playback speed (0.2x to 3x) for local tracks.
- Shows file info (default) or lyrics next to the playing track. Switch between them in one click.
- Plain text and line-by-line synchronized (LRC) lyrics.
- Lyrics mapper: add timings to plain lyrics by hand while the track plays, and save them as synchronized (LRC) lyrics.

### 📚 Library Management

- Audio library scanner.
- Folder view of the library. Move files between folders by drag and drop: the library, queue and playlists follow the files.
- Multi-select in track tables. Drag and drop to reorder the queue and to add tracks to playlists.
- Search tracks, radio stations and playlists. Includes a query language and a visual builder.
- Metadata editing tools (tags, cover art, lyrics).
- Audio file converter with presets: FLAC, AIFF, WAV, MP3, OGG Vorbis, Opus.
- Audio file trimmer.
- Playlists: read M3U8 and M3U, create M3U8.

### 🎨 Personalization

- **Themes**: change the look of the app, or create your own with a simple JSON theme format.
- **Translations**: JSON-based, any language can be added.
- Configurable interface, table row density, hotkeys, and playback behavior.

### 🧩 Plugins

- Extend the app with plugins: add features, tools and menu items.
- New plugins are off by default. Enable them in Settings → Plugins.
- [Official plugins](https://github.com/HardcoreMagazine/MusicWaffle.OfficialPlugins) are included with the installer: AutoTagger, CoverArtFinder, LyricsFinder and RadioExporter.
- A plugin may send data over the network. The official plugins say what they send in their READMEs.
- **NOTE**: A plugin has the same access to your files as the app itself, so *install plugins only from authors you trust*.

### 🚧 Planned & In Development

- Support for more file formats (playlists).
- In-app theme generator.

### ❌ On Hold (scope not defined)

- SoundCloud and Spotify search.
- Podcasts support.
- Audiobooks support.

### 🔍 Help Wanted

- **Translations**: currently, only English is included. [How to add a language](documentation/en/TRANSLATIONS-GUIDE.md).
- **Themes**: made your own? [Share it](documentation/en/THEMES-GUIDE.md#share-your-theme).
- **Testing**: doesn't run on your system, or something looks broken? [Report it](documentation/en/REPORT-ISSUE.md).
- **Ideas**: suggest a feature or a change. [Open an issue](https://github.com/HardcoreMagazine/MusicWaffle/issues).

### 🔒 Privacy

- Works offline\*.
- No personal data is collected or sent anywhere.
- For diagnostics, the app logs its version, your OS name, and OS version.
- Optional update check (**off by default**): asks GitHub if a newer version exists.
  Only the app version is sent, and GitHub sees your IP address (like with any web request).
  **Nothing is downloaded or installed automatically**.
- Logs are stored locally, in the `Logs` folder of the application data folder.
- Logs older than 14 days are auto-deleted (on startup).
- Plugins you install may send data over the network (see Plugins above).

\* - limited functionality (no online features).


## ❗ AI Disclaimer

AI was used to generate parts of the code. All changes were reviewed by at least 1 human.

LLMs are great, but AI-generated code should never be blindly trusted\*\*.

\*\* - author's own opinion.


## 🛠️ Contributions

### [GUIDE: Themes](documentation/en/THEMES-GUIDE.md)

### [GUIDE: Translations](documentation/en/TRANSLATIONS-GUIDE.md)

### [GUIDE: Report an issue](documentation/en/REPORT-ISSUE.md)

### [GUIDE: Creating a plugin (quick start)](documentation/en/PLUGIN-QUICKSTART.md)

### [GUIDE: Creating a plugin (full reference)](documentation/en/PLUGIN-GUIDE.md)

Read [CONTRIBUTING.md](documentation/CONTRIBUTING.md) before sending code changes.

### Configuration

Themes, translations and plugins are loaded from standard application data folders:

| OS      | Path                   |
|---------|------------------------|
| Windows | `%AppData%/MusicWaffle/` |
| Linux   | `~/.config/MusicWaffle/` |



### Tech Stack

- .NET 10 (C#).
- **UI**: [Avalonia UI](https://avaloniaui.net/) 12, MVVM with [CommunityToolkit.Mvvm](https://github.com/CommunityToolkit/dotnet), [ProDataGrid](https://github.com/wieslawsoltes/ProDataGrid).
- **Audio Engine**: fork of [SoundFlow](https://github.com/HardcoreMagazine/SoundFlow) (in `external/SoundFlow`): miniaudio plays the sound, FFmpeg decodes and encodes it.
- **Metadata**: [ATL .NET](https://github.com/Zeugma440/atldotnet) (audio files).
- **Persistence Layer**: Entity Framework Core & SQLite.

### Solution Structure

| Project                  | Purpose                                                                              |
|--------------------------|--------------------------------------------------------------------------------------|
| `MusicWaffle.Core`         | Backend engine: audio playback, database persistence, diagnostics                    |
| `MusicWaffle.Desktop`      | Main application and GUI layer that ties everything together                         |
| `MusicWaffle.Localization` | JSON-based localization system                                                       |
| `MusicWaffle.Plugins`      | Infrastructure for user plugins. The plugins themselves live outside this repository |

### Build

**Prerequisites**
- [Git](https://git-scm.com/downloads)
- [.NET 10 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10.0)

**Clone and build**
```
git clone --recurse-submodules https://github.com/HardcoreMagazine/MusicWaffle.git
cd MusicWaffle
dotnet restore
dotnet build
```
`--recurse-submodules` also downloads SoundFlow, the audio library, into `external/SoundFlow`.
If you cloned without it, run `git submodule update --init`.

**Run**
```
dotnet run --project src/MusicWaffle.Desktop
```

**Publish**

Self-contained, one per platform (no trimming, no "single file").
Run it from the repository root, after the build succeeds:
```
dotnet publish src/MusicWaffle.Desktop -c Release -r win-x64 --self-contained true
dotnet publish src/MusicWaffle.Desktop -c Release -r linux-x64 --self-contained true
```
The result is in `src/MusicWaffle.Desktop/bin/Release/net10.0/<platform>/publish/`.
This folder is the release: ship nothing else from `bin`.
Clean/delete the folder before you publish again, so no old files stay.

- Either platform can be published from either OS.
  The first publish for each platform downloads that platform's .NET runtime. Later publishes use the local cache.
- `-r` also selects the audio libraries (miniaudio and FFmpeg).
  They come from the SoundFlow folder: `external/SoundFlow/Src/Backends/MiniAudio/runtimes/<platform>/native/` and `external/SoundFlow/Codecs/SoundFlow.Codecs.FFMpeg/runtimes/<platform>/native/`.
  The build stops with "No miniaudio library for ..." or "No FFmpeg codec library for ..." when one of them is missing.
  Only `win-x64` and `linux-x64` are supported at this moment.
- Linux files published on Windows lose the "executable" flag. After copying them to Linux, run `chmod +x MusicWaffle`.
- Debug info is embedded in the DLLs: there are no `.pdb` files in the output.
- `MusicWaffle.Plugins.dll` - plugin API. All plugin projects are built around it (see the [plugin guide](documentation/en/PLUGIN-GUIDE.md)).


## ⚖️ License

Licensed under the [AGPL-3](LICENSE.md).

**Dependencies have their own licenses.** 
The audio library is a fork of [SoundFlow](https://github.com/LSXPrime/SoundFlow): the original code is MIT, the changes made in the fork are AGPL-3. 
It bundles [FFmpeg](https://ffmpeg.org/) and LAME (LGPL), miniaudio (MIT or Unlicense), libogg, libvorbis and libopus (BSD-3-Clause). 
The full notices are in `external/SoundFlow/SOUNDFLOW-THIRD-PARTY-NOTICES.txt`.