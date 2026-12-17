using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MusicWaffle.Core.Database.Library;
using MusicWaffle.Core.Database.Models;
using MusicWaffle.Desktop.Services.App;
using MusicWaffle.Desktop.Services.Library;
using MusicWaffle.Plugins;
using MusicWaffle.Plugins.Models;
using MusicWaffle.Plugins.Services;

namespace MusicWaffle.Desktop.Services.Plugins;

/// <summary>
/// The library for one plugin: read-only, straight from the database (no track file is opened)
/// </summary>
internal sealed class PluginLibraryService : IPluginLibrary
{
    private const int MaxCount = 1000;
    
    private readonly SettingsService _settings;
    private readonly PluginPermissions _permissions;
    
    public PluginLibraryService(SettingsService settings, PluginPermissions permissions)
    {
        _settings = settings;
        _permissions = permissions;
    }
    
    public Task<IReadOnlyList<TrackInfo>> GetTracksAsync(CancellationToken cancellationToken = default)
    {
        return ReadTracksAsync(() => LibraryManager.Instance.GetAll(), cancellationToken);
    }
    
    public Task<IReadOnlyList<TrackInfo>> GetFavoriteTracksAsync(CancellationToken cancellationToken = default)
    {
        return ReadTracksAsync(() => LibraryManager.Instance.GetFavorites(), cancellationToken);
    }
    
    public Task<IReadOnlyList<TrackInfo>> GetRecentlyPlayedAsync(int count = 50, CancellationToken cancellationToken = default)
    {
        return ReadTracksAsync(() => LibraryManager.Instance.GetRecentlyPlayed(Clamp(count)), cancellationToken);
    }
    
    public Task<IReadOnlyList<TrackInfo>> GetRecentlyAddedAsync(int count = 50, CancellationToken cancellationToken = default)
    {
        return ReadTracksAsync(() => LibraryManager.Instance.GetRecentlyAdded(Clamp(count)), cancellationToken);
    }
    
    public Task<IReadOnlyList<TrackInfo>> GetRecentlyModifiedAsync(int count = 50, CancellationToken cancellationToken = default)
    {
        return ReadTracksAsync(() => LibraryManager.Instance.GetRecentlyModified(Clamp(count)), cancellationToken);
    }
    
    public Task<IReadOnlyList<TrackInfo>> GetMostPlayedAsync(int count = 25, CancellationToken cancellationToken = default)
    {
        return ReadTracksAsync(() => LibraryManager.Instance.GetMostPlayed(Clamp(count)), cancellationToken);
    }
    
    public Task<IReadOnlyList<TrackInfo>> FindTracksAsync(IReadOnlyCollection<string> locations, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(locations);
        return ReadTracksAsync(() => LibraryManager.Instance.GetByPaths(locations), cancellationToken);
    }
    
    public async Task<TrackInfo?> GetTrackAsync(string location, CancellationToken cancellationToken = default)
    {
        _permissions.Require(PluginPermission.LibraryRead);
        ArgumentException.ThrowIfNullOrWhiteSpace(location);
        
        var row = await Task.Run(() => LibraryManager.Instance.GetByPath(location), cancellationToken).ConfigureAwait(false);
        return row != null ? PluginMapper.ToTrackInfo(row) : null;
    }
    
    public Task<IReadOnlyList<PlaylistInfo>> GetPlaylistsAsync(CancellationToken cancellationToken = default)
    {
        _permissions.Require(PluginPermission.LibraryRead);
        
        var directory = _settings.Live.General.PlaylistsDirectory;
        return Task.Run<IReadOnlyList<PlaylistInfo>>(
            () => PlaylistManagerService.GetAll(directory).Select(PluginMapper.ToPlaylistInfo).ToList(), cancellationToken);
    }
    
    public Task<IReadOnlyList<RadioStationInfo>> GetRadioStationsAsync(CancellationToken cancellationToken = default)
    {
        _permissions.Require(PluginPermission.LibraryRead);
        
        return Task.Run<IReadOnlyList<RadioStationInfo>>(
            () => RadioStationManagerService.GetAll().Select(PluginMapper.ToRadioStationInfo).ToList(), cancellationToken);
    }
    
    private Task<IReadOnlyList<TrackInfo>> ReadTracksAsync(Func<List<LibraryTrack>> read, CancellationToken cancellationToken)
    {
        _permissions.Require(PluginPermission.LibraryRead);
        
        return Task.Run<IReadOnlyList<TrackInfo>>(() => read().Select(PluginMapper.ToTrackInfo).ToList(), cancellationToken);
    }
    
    private static int Clamp(int count) => Math.Clamp(count, 1, MaxCount);
}
