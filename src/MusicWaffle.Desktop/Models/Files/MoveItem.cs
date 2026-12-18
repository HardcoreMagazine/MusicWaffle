using MusicWaffle.Desktop.Models.Player;

namespace MusicWaffle.Desktop.Models.Files;

/// <summary>
/// A file to move, and the track object that is the file (null when there is none)
/// </summary>
internal sealed class MoveItem
{
    public string Location { get; }
    public Track? Track { get; }
    
    public MoveItem(string location, Track? track)
    {
        Location = location;
        Track = track;
    }
}