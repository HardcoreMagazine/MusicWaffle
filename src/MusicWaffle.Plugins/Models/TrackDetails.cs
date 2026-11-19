namespace MusicWaffle.Plugins.Models;

/// <summary>
/// A track as its file is now (read from the file, not from the library)
/// </summary>
public sealed record TrackDetails
{
    public required TrackInfo Info { get; init; }
    
    /// <summary>
    /// Plain lyrics. Null = the file has none
    /// </summary>
    public string? UnsyncedLyrics { get; init; }
    
    /// <summary>
    /// Synchronized lyrics as LRC text, one line per phrase: "[mm:ss.fff] text". Null = the file has none
    /// </summary>
    public string? SyncedLyrics { get; init; }
}
