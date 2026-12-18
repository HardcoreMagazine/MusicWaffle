using MusicWaffle.Desktop.Models.Player.Lyrics;

namespace MusicWaffle.Desktop.Models.Player;

/// <summary>
/// What is read from the file of a track that came back (its drive was plugged in again): the lyrics and the cover art
/// </summary>
internal sealed class RestoredTrackData
{
    public TrackLyrics? Lyrics { get; }
    public byte[]? CoverArt { get; }
    
    public RestoredTrackData(TrackLyrics? lyrics, byte[]? coverArt)
    {
        Lyrics = lyrics;
        CoverArt = coverArt;
    }
}