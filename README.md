# MusicWaffle

A free and open-source, all-in-one music player and library manager for Linux and Windows.
Play local audio files, edit tags and cover art, and follow synced lyrics.
No personal data is collected.


## DOWNLOAD
- [Linux 64-bit](TODO) (tested with Ubuntu Desktop 26.x)
- [Windows 64-bit](TODO) (tested with Windows 10)


## System Requirements
- [.NET 10 Runtime](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) installed locally (.NET 10 SDK will do too).
- Screen with resolution of at least 1280 by 720 pixels.

## AI (LLMs) Disclamer

AI was used to generate code for the project, but most of the work was done by hand. 
AI-generated code should never be blindly trusted.


## Key Features

### HiFi Playback
- **Powered by BASS**: Utilizes the BASS libraries for robust audio processing on Windows and Linux.
- **Metadata Controls**: Easy metadata tags management.
- **Lyrics Engine**: Supports both unsynchronized and synchronized (LRC) lyrics.

### Library Management Toolkit
- Automatically detects files from your local folders.
- Native support for Playlists, Podcasts, Audiobooks, and Online Radio [**in development**].
- Metadata Editing: A dedicated property editor allows you to modify embedded metadata (including cover art) directly within the application.
- Search Integration: Integrated search capabilities for SoundCloud and Spotify [**in development**].

### Personalization
- **Theming**: Switch between Light and Dark modes with custom JSON-based themes.
- **Localization**: Full support for multi-language interfaces using a lightweight, JSON-driven localization system.
- Customizable Interface, Hotkeys & Playback Behaviors.

### Privacy
- No personal data is collected / sent.
- Following technical data is collected (logged) for diagnostic purposes: 
- + application version
- + OS name
- + OS version 
- All logs are stored locally, on your machine.
- Logs older than 14 days are deleted on startup.

### Extensibility
Plugin system [**in development**].


## Tech Stack

- .NET 10
- Avalonia UI (MVVM/Community)
- **Audio Engine**: ManagedBass (wrapper) + BASS (libraries)
- **Persistence Layer**: Entity Framework Core & SQLite


## Project Structure
- `MusicWaffle.Core` - Backend engine handling audio playback, database persistence, and diagnostic services.
- `MusicWaffle.Desktop` - Base application, frontend GUI layer that orchestrates other parts.
- `MusicWaffle.Localization` - JSON-based localization system.
- `MusicWaffle.Plugins` - Infrastructure for user plugins.


## Contributions

### Configuration
Themes and translations are loaded from standard application data folders:
- **Windows**: `%AppData%/MusicWaffle/`
- **Linux**: `~/.config/MusicWaffle/`


## License
This project is licensed under the [AGPL-3 License](LICENSE.md). 

Note that third-party dependencies may have their own specific licensing requirements.
