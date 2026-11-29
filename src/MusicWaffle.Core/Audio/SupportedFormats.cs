namespace MusicWaffle.Core.Audio;

/// <summary>
/// Global list of supported file formats
/// </summary>
public static class SupportedFormats
{
    public static readonly string[] Audio =
    [
        ".mp3",
        ".ogg",
        ".wav",
        ".aiff",
        ".aif",
        ".flac",
        ".opus",
        ".m4a",
        ".mp4",
        ".aac",
        ".ape",
        ".mka",
        ".webm",
    ];
    
    public static readonly string[] Playlist = 
    [
        ".m3u8",
        ".m3u",
    ];
}