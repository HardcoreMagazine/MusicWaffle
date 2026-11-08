# MusicWaffle

A free and open-source, all-in-one music player and library manager for Linux and Windows.
Play local audio files, edit tags and cover art, and follow synced lyrics.
No personal data is collected.


## 📥 DOWNLOAD
- [Linux 64-bit](https://github.com/HardcoreMagazine/MusicWaffle/releases/download/0.16.1/MusicWaffle.0.16.1-alpha.Linux.x64.zip) (not tested)
- [Windows 64-bit](https://github.com/HardcoreMagazine/MusicWaffle/releases/download/0.16.1/MusicWaffle.0.16.1-alpha.Win.x64.zip) (tested with Windows 10)


## 🖥️ System Requirements
- [.NET 10 Runtime](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) installed locally (.NET 10 SDK will do too).
- Screen with resolution of at least 1280 by 720 pixels.
- SSD is highly recommended when working with local files (hopefully this is a temporary requirement).


## ✨ Features

### 🔊 Audio Playback
- Plays local audio files.
- Supported audio formats: MP3, OGG, WAV, AIFF, FLAC.
- Displays file info (default) or lyrics during playback - switch between displays in one click.
- Supports plain text and line-by-line synchronized (LRC) lyrics.

### 📚 Library Management
- Audio library scanner.
- Metadata editing tools (tags, cover art, lyrics).

### 🎨 Personalization
- **Themes**: change the look of the app, or create your own with simple JSON theme format.
- **Translations**: JSON-based, any language can be added.
- Configurable interface, hotkeys, and playback behavior.

### 🚧 Planned & In Development
- Search bar with its own query language.
- File format conversion with presets.
- Playlists, podcasts, audiobooks, and online radio.
- SoundCloud and Spotify search.
- Support for more file formats.
- Plugin system.
- In-app theme generator.

### 🔒 Privacy
- Works offline\*.
- No personal data is collected or sent anywhere.
- For diagnostics, the app logs its version, your OS name, and OS version.
- Logs are stored locally, on your machine.
- Logs older than 14 days are auto-deleted (on startup).

\* - limited functionality (no online features).

## ❗ AI (LLMs) Disclaimer
AI was used to generate parts of the code, but most of the work was done by hand.
AI-generated code should never be blindly trusted\*\*.

\*\* - author's own opinion.


## 🛠️ Contributions

### Configuration
Themes and translations are loaded from standard application data folders:

| OS      | Path                  |
|---------|-----------------------|
| Windows | `%AppData%/MusicWaffle/` |
| Linux   | `~/.config/MusicWaffle/` |

#### [GUIDE: Adding & modifying existing new theme](TODO)

#### [GUIDE: Adding your language](TODO)

### Tech Stack

- .NET 10 (C#).
- [Avalonia UI](https://avaloniaui.net/) (MVVM/Community).
- **Audio Engine**: ManagedBass (wrapper) + BASS (native libraries).
- **Persistence Layer**: Entity Framework Core & SQLite.

### Solution Structure
| Project                    | Purpose                                                            |
|----------------------------|--------------------------------------------------------------------|
| `MusicWaffle.Core`         | Backend engine: audio playback, database persistence, diagnostics  |
| `MusicWaffle.Desktop`      | Main application and GUI layer that ties everything together       |
| `MusicWaffle.Localization` | JSON-based localization system                                     |
| `MusicWaffle.Plugins`      | Infrastructure for user plugins                                    |

### Build

**Prerequisites**
- [Git](https://git-scm.com/downloads)
- [.NET 10 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10.0)

**Clone and build**
```
git clone https://github.com/HardcoreMagazine/MusicWaffle.git
cd MusicWaffle
dotnet restore
dotnet build
```

**Run**
```
dotnet run --project MusicWaffle.Desktop
```


## ⚖️ License
Licensed under [AGPL-3](LICENSE.md). 

Third-party dependencies may have their own licensing requirements.
