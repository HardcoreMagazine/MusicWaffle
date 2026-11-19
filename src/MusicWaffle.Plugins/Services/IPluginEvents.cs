using MusicWaffle.Plugins.Models;

namespace MusicWaffle.Plugins.Services;

/// <summary>
/// What happens in the player. Every handler is called on a thread pool thread, in the order the events happened, one at a time
/// (a slow handler delays the next events of this plugin only); a handler that throws is logged and skipped.
/// Handlers are removed when the plugin is stopped. Permission: playback.read
/// </summary>
public interface IPluginEvents
{
    /// <summary>
    /// The queue has another active item (null = there is none). Raised for items that can be played only
    /// </summary>
    public event Action<MediaItemInfo?>? ActiveItemChanged;
    
    public event Action<PlaybackState>? PlaybackStateChanged;
    
    /// <summary>
    /// A track played to its end (a stream never ends, a skip is not an end)
    /// </summary>
    public event Action<MediaItemInfo>? ItemEnded;
    
    /// <summary>
    /// Something changed in a track: tags, lyrics, pictures, rating, favorite flag, play count, last played time
    /// </summary>
    public event Action<TrackInfo>? TrackChanged;
    
    /// <summary>
    /// Items were added to the queue, removed, moved
    /// </summary>
    public event Action? QueueChanged;
}
