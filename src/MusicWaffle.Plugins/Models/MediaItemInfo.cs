namespace MusicWaffle.Plugins.Models;

/// <summary>
/// Anything the application can list or play: a track, a station, a playlist
/// </summary>
public sealed record MediaItemInfo
{
    public required MediaKind Kind { get; init; }
    
    /// <summary>
    /// File path, or the address of a stream
    /// </summary>
    public required string Location { get; init; }
    
    /// <summary>
    /// Title of a track, name of a station or a playlist
    /// </summary>
    public string Title { get; init; } = string.Empty;
    
    /// <summary>
    /// Artist of a track, genre of a station
    /// </summary>
    public string SubTitle { get; init; } = string.Empty;
    
    /// <summary>
    /// Seconds. 0 = unknown, or a live stream
    /// </summary>
    public double Duration { get; init; }
}
