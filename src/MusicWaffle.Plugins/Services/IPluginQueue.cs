using MusicWaffle.Plugins.Models;

namespace MusicWaffle.Plugins.Services;

/// <summary>
/// The playback queue. Its items are tracks (identified by file path) and stations (identified by address; they must be in the library).
/// A playlist is not an item, but its entries are
/// </summary>
public interface IPluginQueue
{
    /// <summary>
    /// The queue as it is now, in playback order. Permission: playback.read
    /// </summary>
    public Task<IReadOnlyList<MediaItemInfo>> GetItemsAsync();
    
    /// <summary>
    /// Position of the active item in the queue, -1 = none. Permission: playback.read
    /// </summary>
    public Task<int> GetActiveIndexAsync();
    
    /// <summary>
    /// Makes the item active and starts it. Permission: queue.control
    /// </summary>
    public Task PlayNowAsync(MediaItemInfo item);
    
    /// <summary>
    /// Puts the item after the active one. Permission: queue.control
    /// </summary>
    public Task AddNextAsync(MediaItemInfo item);
    
    /// <summary>
    /// Puts the item at the end of the queue. Permission: queue.control
    /// </summary>
    public Task AddLastAsync(MediaItemInfo item);
    
    /// <summary>
    /// Replaces the queue with the items and starts the one at "startIndex". Permission: queue.control
    /// </summary>
    public Task PlayAsync(IReadOnlyList<MediaItemInfo> items, int startIndex = 0);
}
