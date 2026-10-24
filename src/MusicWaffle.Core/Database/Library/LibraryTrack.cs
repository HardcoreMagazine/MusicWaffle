using System.ComponentModel.DataAnnotations;
using MusicWaffle.Core.Audio.Models;

namespace MusicWaffle.Core.Database.Library;

public class LibraryTrack : IMediaItem
{
    /// <summary>
    /// Full path to file
    /// </summary>
    [Key] public string Location { get; private set; }
    
    /// <summary>
    /// Title tag
    /// </summary>
    public string Title { get; set; }
    
    /// <summary>
    /// Artist tag
    /// </summary>
    public string SubTitle { get; set; }
    
    /// <summary>
    /// Duration
    /// </summary>
    public double Duration { get; set; }
    
    // file-linked properties
    public string Filename { get; set; }
    public string Album { get; set; }
    public string AlbumArtist { get; set; }
    public string Publisher { get; set; }
    public string Composer { get; set; }
    public string Conductor { get; set; }
    public string Genre { get; set; }
    public string Comment { get; set; }
    public string Number { get; set; }
    public string NumberOfTotal { get; set; }
    public string Year { get; set; }
    public string Lyrics { get; set; } // always stored in plaintext
    public string Codec { get; set; }
    public string SampleRate { get; set; }
    public string Bitrate { get; set; }
    public string BitrateMode { get; set; }
    public string Encoder { get; set; }
    public string ChannelMode { get; set; }
    public long Size { get; set; }
    public DateTime DateCreated { get; set; }
    public DateTime DateModified { get; set; }
    
    // db-linked properties
    public int TrackRating { get; set; }
    public int AlbumRating { get; set; }
    public bool IsFavorite { get; set; }
    public int PlayCount { get; set; }
    public DateTime? LastPlayedAt { get; set; } = null;
    public DateTime AddedAt { get; set; } = DateTime.Now;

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
}