using MusicWaffle.Plugins.Models;

namespace MusicWaffle.Plugins.Services;

/// <summary>
/// What the library holds. The answers come from the library database: no track file is opened (so they are quick),
/// and they are as old as the last scan of the file. The calls with a count give at most that many tracks;
/// the count is kept between 1 and 1000. Permission: library.read
/// </summary>
public interface IPluginLibrary
{
    public Task<IReadOnlyList<TrackInfo>> GetTracksAsync(CancellationToken cancellationToken = default);
    
    public Task<IReadOnlyList<TrackInfo>> GetFavoriteTracksAsync(CancellationToken cancellationToken = default);
    
    public Task<IReadOnlyList<TrackInfo>> GetRecentlyPlayedAsync(int count = 50, CancellationToken cancellationToken = default);
    
    public Task<IReadOnlyList<TrackInfo>> GetRecentlyAddedAsync(int count = 50, CancellationToken cancellationToken = default);
    
    public Task<IReadOnlyList<TrackInfo>> GetRecentlyModifiedAsync(int count = 50, CancellationToken cancellationToken = default);
    
    public Task<IReadOnlyList<TrackInfo>> GetMostPlayedAsync(int count = 25, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// The tracks with these paths; a file the library does not know is left out
    /// </summary>
    public Task<IReadOnlyList<TrackInfo>> FindTracksAsync(IReadOnlyCollection<string> locations, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Null when the library does not know the file
    /// </summary>
    public Task<TrackInfo?> GetTrackAsync(string location, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Playlists of the playlists folder
    /// </summary>
    public Task<IReadOnlyList<PlaylistInfo>> GetPlaylistsAsync(CancellationToken cancellationToken = default);
    
    public Task<IReadOnlyList<RadioStationInfo>> GetRadioStationsAsync(CancellationToken cancellationToken = default);
}
