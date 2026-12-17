namespace MusicWaffle.Core.Audio.Models.Playback;

public interface IMediaItem
{
    /// <summary>
    /// Where item is located (e.g. file path or a stream URL)
    /// </summary>
    public string Location { get; }
    
    /// <summary>
    /// Item title (e.g. track title/station name/episode title)
    /// </summary>
    public string Title { get; }
    
    /// <summary>
    /// Item's subtitle (e.g. artist/station genre/podcast name)
    /// </summary>
    public string SubTitle { get; }
    
    /// <summary>
    /// Duration is seconds. Value of 0 means unknown / live stream.
    /// </summary>
    public double Duration { get; }
}