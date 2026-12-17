using System.ComponentModel.DataAnnotations;
using MusicWaffle.Core.Audio.Models.Playback;

namespace MusicWaffle.Core.Database.Models;

public class LibraryTrack : IMediaItem
{
    /// <summary>
    /// Full path to file
    /// </summary>
    [Key] public string Location { get; private set; }

    /// <summary>
    /// Title tag
    /// </summary>
    public string Title { get; set; } = string.Empty;
    
    /// <summary>
    /// Artist tag
    /// </summary>
    public string SubTitle { get; set; } = string.Empty;

    /// <summary>
    /// Duration
    /// </summary>
    public double Duration { get; set; } = 0d;
    
    // file-linked properties
    public string Filename { get; set; } = string.Empty;
    public string Album { get; set; } = string.Empty;
    public string AlbumArtist { get; set; } = string.Empty;
    public string Publisher { get; set; } = string.Empty;
    public string Composer { get; set; } = string.Empty;
    public string Conductor { get; set; } = string.Empty;
    public string Genre { get; set; } = string.Empty;
    public string Comment { get; set; } = string.Empty;
    public string Number { get; set; } = string.Empty;
    public string NumberOfTotal { get; set; } = string.Empty;
    public string Year { get; set; } = string.Empty;
    public string Lyrics { get; set; }  = string.Empty; // always stored in plaintext
    public string Codec { get; set; } = string.Empty;
    public string SampleRate { get; set; } = string.Empty;
    public string Bitrate { get; set; } = string.Empty;
    public string BitrateMode { get; set; } = string.Empty;
    public string Encoder { get; set; } = string.Empty;
    public string ChannelMode { get; set; } = string.Empty;
    public long Size { get; set; } = 0L;
    public DateTime DateCreated { get; set; }
    public DateTime DateModified { get; set; }
    
    // db-linked properties
    public int TrackRating { get; set; }
    public int AlbumRating { get; set; }
    public bool IsFavorite { get; set; }
    public int PlayCount { get; set; }
    public DateTime? LastPlayedAt { get; set; } = null;
    public DateTime AddedAt { get; set; } = DateTime.Now;

    private LibraryTrack() {}
    
    public LibraryTrack
    (
        string location,
        string title,
        string artist,
        double duration,
        string filename,
        string album,
        string albumArtist,
        string publisher,
        string composer,
        string conductor,
        string genre,
        string comment,
        string number,
        string numberTotal,
        string year,
        string lyrics,
        string codec,
        string sampleRate,
        string bitrate,
        string bitrateMode,
        string encoder,
        string channelMode,
        long size,
        DateTime dateCreated,
        DateTime dateModified
    )
    {
        Location = location;
        Title = title;
        SubTitle = artist;
        Duration = duration;
        Filename = filename;
        Album = album;
        AlbumArtist = albumArtist;
        Publisher = publisher;
        Composer = composer;
        Conductor = conductor;
        Genre = genre;
        Comment = comment;
        Number = number;
        NumberOfTotal = numberTotal;
        Year = year;
        Lyrics = lyrics;
        Codec = codec;
        SampleRate = sampleRate;
        Bitrate = bitrate;
        BitrateMode = bitrateMode;
        Encoder = encoder;
        ChannelMode = channelMode;
        Size = size;
        DateCreated = dateCreated;
        DateModified = dateModified;
    }
    
    public bool IsSameAlbum(LibraryTrack other)
    {
        if (!string.Equals(AlbumArtist, other.AlbumArtist, StringComparison.Ordinal))
        {
            return false;
        }
        else
        {
            if (string.IsNullOrWhiteSpace(Album))
            {
                return false;
            }
            else
            {
                return string.Equals(Album, other.Album, StringComparison.Ordinal);
            }
        }
    }
}