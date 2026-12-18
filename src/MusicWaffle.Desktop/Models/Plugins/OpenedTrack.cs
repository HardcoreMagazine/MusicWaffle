using MusicWaffle.Desktop.Models.Player;

namespace MusicWaffle.Desktop.Models.Plugins;

/// <summary>
/// A track a plugin asked for, read from its file: null when the file does not exist or can not be read.
/// Tells whether the library knows the file
/// </summary>
internal sealed class OpenedTrack
{
    public Track? Track { get; }
    public bool InLibrary { get; }
    
    public OpenedTrack(Track? track, bool inLibrary)
    {
        Track = track;
        InLibrary = inLibrary;
    }
}
