namespace MusicWaffle.Core.Audio.Models.Playback;

public interface IMediaItem
{
    /// <summary>
    /// Where the item is located, for example a file path or a stream URL
    /// </summary>
    public string Location { get; }
    
    /// <summary>
    /// The item's title: a track title, a station name or an episode title
    /// </summary>
    public string Title { get; }
    
    /// <summary>
    /// The item's subtitle: an artist, a station genre or a podcast name
    /// </summary>
    public string SubTitle { get; }
    
    /// <summary>
    /// Duration in seconds. 0 means unknown or a live stream
    /// </summary>
    public double Duration { get; }
}