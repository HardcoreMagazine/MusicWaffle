using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Messaging;
using MusicWaffle.Core.Audio.Models.Playback;
using MusicWaffle.Desktop.Models.Messages;
using MusicWaffle.Desktop.Services.Library;
using MusicWaffle.Plugins;
using MusicWaffle.Plugins.Models;
using MusicWaffle.Plugins.Services;

namespace MusicWaffle.Desktop.Services.Plugins;

/// <summary>
/// The queue for one plugin
/// </summary>
internal sealed class PluginQueueService : IPluginQueue
{
    private readonly PluginHost _host;
    private readonly PluginPermissions _permissions;
    
    public PluginQueueService(PluginHost host, PluginPermissions permissions)
    {
        _host = host;
        _permissions = permissions;
    }
    
    public Task<IReadOnlyList<MediaItemInfo>> GetItemsAsync()
    {
        _permissions.Require(PluginPermission.PlaybackRead);
        
        return PluginUIThread.RunAsync<IReadOnlyList<MediaItemInfo>>(() => _host.Queue.Items
            .Select(x => PluginMapper.ToMediaItemInfo(x.Item))
            .OfType<MediaItemInfo>()
            .ToList());
    }
    
    public Task<int> GetActiveIndexAsync()
    {
        _permissions.Require(PluginPermission.PlaybackRead);
        
        return PluginUIThread.RunAsync(() => _host.Queue.ActiveIndex);
    }
    
    public Task PlayNowAsync(MediaItemInfo item)
    {
        return RequestAsync(item, TableAction.PlayNow);
    }
    
    public Task AddNextAsync(MediaItemInfo item)
    {
        return RequestAsync(item, TableAction.AddNext);
    }
    
    public Task AddLastAsync(MediaItemInfo item)
    {
        return RequestAsync(item, TableAction.AddLast);
    }
    
    public async Task PlayAsync(IReadOnlyList<MediaItemInfo> items, int startIndex = 0)
    {
        _permissions.Require(PluginPermission.QueueControl);
        ArgumentNullException.ThrowIfNull(items);
        if (items.Count == 0 || startIndex < 0 || startIndex >= items.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(startIndex), "There is no item at this position");
        }
        
        // the queue holds tracks, or one station
        var resolved = new List<IMediaItem>();
        if (items.All(x => x.Kind == MediaKind.Track))
        {
            // the application opens files this way everywhere (a file it does not know yet becomes a row of the library)
            var files = items.Where(x => File.Exists(x.Location)).Select(x => new FileInfo(x.Location)).ToArray();
            var tracks = await Task.Run(() => TrackManagerService.GetByLocations(files)).ConfigureAwait(false);
            resolved.AddRange(tracks.Where(x => !x.Inaccessible));
        }
        else
        {
            if (items.Count == 1 && items[0].Kind == MediaKind.RadioStation)
            {
                resolved.Add(await ResolveAsync(items[0]).ConfigureAwait(false));
            }
            else
            {
                throw new ArgumentException("Only tracks, or one radio station, can be played together", nameof(items));
            }
        }
        
        var start = resolved.FirstOrDefault(x => string.Equals(x.Location, items[startIndex].Location, StringComparison.Ordinal))
                    ?? resolved.FirstOrDefault(x => string.Equals(x.Location, items[startIndex].Location, StringComparison.OrdinalIgnoreCase));
        if (start == null)
        {
            throw new FileNotFoundException("The item can not be played", items[startIndex].Location);
        }
        
        await PluginUIThread.RunAsync(() =>
        {
            WeakReferenceMessenger.Default.Send(new Messages.QueueRebuildRequest(resolved, start));
            
            // the queue starts the item only when the user's double-click setting says so: this request makes it play in any case
            WeakReferenceMessenger.Default.Send(new Messages.PlayRequested());
        }).ConfigureAwait(false);
    }
    
    private async Task RequestAsync(MediaItemInfo item, TableAction action)
    {
        _permissions.Require(PluginPermission.QueueControl);
        ArgumentNullException.ThrowIfNull(item);
        
        var resolved = await ResolveAsync(item).ConfigureAwait(false);
        await PluginUIThread.RunAsync(() =>
        {
            WeakReferenceMessenger.Default.Send(new Messages.QueueRequest(resolved, action));
        }).ConfigureAwait(false);
    }
    
    /// <summary>
    /// The object the application keeps for the item: a track is read from its file, a station is taken from the library
    /// </summary>
    private static async Task<IMediaItem> ResolveAsync(MediaItemInfo item)
    {
        switch (item.Kind)
        {
            case MediaKind.Track:
                if (!File.Exists(item.Location))
                {
                    throw new FileNotFoundException("The file does not exist", item.Location);
                }
                var track = await Task.Run(() => TrackManagerService.GetByLocations([new FileInfo(item.Location)]).FirstOrDefault())
                    .ConfigureAwait(false);
                return track is { Inaccessible: false } 
                    ? track 
                    : throw new FileNotFoundException("The file does not exist or can not be read", item.Location);
            case MediaKind.RadioStation:
                var station = await Task.Run(() => RadioStationManagerService.GetAll()
                        .FirstOrDefault(x => string.Equals(x.Location, item.Location, StringComparison.OrdinalIgnoreCase)))
                    .ConfigureAwait(false);
                return station ?? throw new ArgumentException($"The station is not in the library: '{item.Location}'");
            default:
                throw new ArgumentException("Only tracks and radio stations can be queued");
        }
    }
}
