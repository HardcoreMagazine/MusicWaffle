# MusicWaffle.Core

The backend part of MusicWaffle, provides audio playback, application persistence, and diagnostic services


## Project Structure

- `Audio/`: The audio logic: players (`SoundFlowPlayer`, `SoundFlowRadioPlayer`, `SoundFlowPreviewPlayer`), converters, effects, supported formats
- `Database/`: Handles data persistence: the library (tracks, playlists, radio stations) and user preferences
- `Diagnostics/`: Logging utilities
- `Search/`: The search engine: query language, parser and matcher for tracks, radio stations and playlists


## External Dependencies

- **SoundFlow** (a fork, the git submodule `external/SoundFlow`): The audio library. 
  Plays through miniaudio and decodes and encodes through FFmpeg, both pre-compiled C libraries
- **Entity Framework Core (Sqlite)**: Local database & persistence layer


## Licensing

This project is licensed under the [AGPL-3 License](LICENSE.md)

Note that **dependencies may have their own specific licensing requirements**
