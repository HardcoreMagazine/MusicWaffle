# MusicWaffle.Core

The backend part of MusicWaffle, provides audio playback, application persistence, and diagnostic services


## Project Structure

- `Audio/`: Contains the primary audio playback logic, including `BassAudioPlayer`
- `Database/`: Handles data persistence, such as player state and application preferences
- `Diagnostics/`: Logging utilities


## External Dependencies

- [BASS libraries](https://www.un4seen.com/index.php) - unmanaged resource / 3rd party / pre-compiled C libraries - used for audio
- **ManagedBass, ManagedBass.Fx**: The underlying C library wrappers for audio processing
- **Entity Framework Core (Sqlite)**: Local database & persistence layer
- **Newtonsoft.Json**: Data serialization/de-serialization, used with SQLite for persistence


## Licensing

This project is licensed under the [AGPL-3 License](LICENSE.md)

Note that **dependencies may have their own specific licensing requirements**

