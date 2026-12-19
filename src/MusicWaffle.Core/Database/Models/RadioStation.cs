using System.ComponentModel.DataAnnotations;
using MusicWaffle.Core.Audio.Models.Playback;

namespace MusicWaffle.Core.Database.Models;

public class RadioStation : IMediaItem
{
    /// <summary>
    /// Always 0: a live stream has no length (the player and the queue read 0 as "no end")
    /// </summary>
    public double Duration => 0d;
    
    /// <summary>
    /// ID for the database
    /// </summary>
    [Key] public int ID { get; private set; }

    /// <summary>
    /// Station URL
    /// </summary>
    public string Location { get; set; } = string.Empty;
    
    /// <summary>
    /// Station Name
    /// </summary>
    public string Title { get; set; } = string.Empty;
    
    /// <summary>
    /// Genre
    /// </summary>
    public string SubTitle { get; set; } = string.Empty;
    
    private RadioStation() {}
    
    public RadioStation(string location, string title, string subTitle)
    {
        Location = location;
        Title = title;
        SubTitle = subTitle;
    }
}