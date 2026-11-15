using MusicWaffle.Core.Audio.Models;

namespace MusicWaffle.Core.Database.Library;

public class Playlist : IMediaItem
{
    /// <summary>
    /// Full path of the playlist file
    /// </summary>
    public string Location { get; }
    /// <summary>
    /// Display name (playlist title or a file name)
    /// </summary>
    public string Title { get; set; }
    /// <summary>
    /// Unused
    /// </summary>
    public string SubTitle => string.Empty;
    /// <summary>
    /// Total of all entries with a known duration
    /// </summary>
    public double Duration => Entries.Sum(x => x.Duration);
    
    public int ItemCount => Entries.Count;
    
    public DateTime DateModified { get; }
    
    public List<PlaylistEntry> Entries { get; }
    
    public Playlist(string location, string title, DateTime dateModified, List<PlaylistEntry> entries)
    {
        Location = location;
        Title = title;
        DateModified = dateModified;
        Entries = entries;
    }
}