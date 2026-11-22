namespace MusicWaffle.Plugins.Models;

/// <summary>
/// A playlist file of the playlists folder
/// </summary>
public sealed record PlaylistInfo
{
    /// <summary>
    /// Full path of the playlist file
    /// </summary>
    public required string Location { get; init; }
    
    public string Title { get; init; } = string.Empty;
    public IReadOnlyList<MediaItemInfo> Entries { get; init; } = [];
}
