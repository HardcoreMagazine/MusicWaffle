using MusicWaffle.Plugins.Models;

namespace MusicWaffle.Plugins.Services;

/// <summary>
/// What happens in the player. Every handler is called on a thread pool thread, one at a time, in the order the events happened
/// (a slow handler delays only the later events of its own plugin). A handler that throws is logged and skipped.
/// Handlers are removed when the plugin is stopped. Permission: playback.read
/// </summary>
public interface IPluginEvents
{
    /// <summary>
    /// The active item of the queue changed (null means there is none). Raised only for items that can be played
    /// </summary>
    public event Action<MediaItemInfo?>? ActiveItemChanged;
    
    public event Action<PlaybackState>? PlaybackStateChanged;
    
    /// <summary>
    /// A track played to its end. A stream never ends, and a skip is not an end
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
