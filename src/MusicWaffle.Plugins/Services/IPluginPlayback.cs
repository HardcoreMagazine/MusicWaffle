using MusicWaffle.Plugins.Models;

namespace MusicWaffle.Plugins.Services;

/// <summary>
/// The player
/// </summary>
public interface IPluginPlayback
{
    /// <summary>
    /// Null when nothing is selected for playback. Permission: playback.read
    /// </summary>
    public MediaItemInfo? ActiveItem { get; }
    
    /// <summary>
    /// Library data of the active item when it is a track. Permission: playback.read
    /// </summary>
    public TrackInfo? ActiveTrack { get; }
    
    /// <summary>
    /// Permission: playback.read
    /// </summary>
    public PlaybackState State { get; }
    
    /// <summary>
    /// Seconds. For a station: 0 at the live edge, below 0 for the seconds behind it. Permission: playback.read
    /// </summary>
    public double Position { get; }
    
    /// <summary>
    /// 0-100. Permission: playback.read
    /// </summary>
    public double Volume { get; }
    
    /// <summary>
    /// Permission: playback.read
    /// </summary>
    public bool IsMuted { get; }
    
    /// <summary>
    /// Starts or resumes the active item. Permission: playback.control
    /// </summary>
    public Task PlayAsync();
    
    /// <summary>
    /// Permission: playback.control
    /// </summary>
    public Task PauseAsync();
    
    /// <summary>
    /// Stops and returns to the start. Permission: playback.control
    /// </summary>
    public Task StopAsync();
    
    /// <summary>
    /// Moves inside the active item. For a station: inside the part of it that is held in memory, as seconds from the live edge
    /// (0 is the live edge, minus the length that is held is the oldest part). Permission: playback.control
    /// </summary>
    public Task SeekAsync(double seconds);
    
    /// <summary>
    /// 0-100. Permission: playback.control
    /// </summary>
    public Task SetVolumeAsync(double volume);
    
    /// <summary>
    /// Permission: playback.control
    /// </summary>
    public Task SetMutedAsync(bool muted);
    
    /// <summary>
    /// The queue goes to the previous item (the rules of the previous-button). Permission: playback.control
    /// </summary>
    public Task PreviousAsync();
    
    /// <summary>
    /// The queue goes to the next item (the rules of the next-button). Permission: playback.control
    /// </summary>
    public Task NextAsync();
}
