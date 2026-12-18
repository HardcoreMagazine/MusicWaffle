using MusicWaffle.Core.Audio.Models.Playback;

namespace MusicWaffle.Core.Database.Models;

public class Playlist : IMediaItem
{
    /// <summary>
    /// Unused
    /// </summary>
    public string SubTitle => string.Empty;
    
    /// <summary>
    /// Total of all entries with a known duration
    /// </summary>
    public double Duration => Entries.Sum(x => x.Duration);
    
    public int ItemCount => Entries.Count;
    
    /// <summary>
    /// Full path of the playlist file
    /// </summary>
    public string Location { get; }
    
    /// <summary>
    /// Date last modified
    /// </summary>
    public DateTime DateModified { get; }
    
    /// <summary>
    /// Playlist items
    /// </summary>
    public List<PlaylistEntry> Entries { get; }
    
    /// <summary>
    /// Display name (playlist title or a file name)
    /// </summary>
    public string Title { get; set; }
    
    public Playlist(string location, string title, DateTime dateModified, List<PlaylistEntry> entries)
    {
        Location = location;
        Title = title;
        DateModified = dateModified;
        Entries = entries;
    }
}