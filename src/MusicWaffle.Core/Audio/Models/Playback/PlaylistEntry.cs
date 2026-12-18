namespace MusicWaffle.Core.Audio.Models.Playback;

public class PlaylistEntry : IMediaItem
{
    /// <summary>
    /// Full path to the item
    /// </summary>
    public string Location { get; set; }
    // Track title
    public string Title { get; set; }
    /// <summary>
    /// Artist
    /// </summary>
    public string SubTitle { get; set; }
    /// <summary>
    /// Track duration
    /// </summary>
    public double Duration { get; set; }
    
    public PlaylistEntry(string location, string title, string subTitle, double duration)
    {
        Location = location;
        Title = title;
        SubTitle = subTitle;
        Duration = duration;
    }
}