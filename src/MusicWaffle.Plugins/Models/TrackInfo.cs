namespace MusicWaffle.Plugins.Models;

/// <summary>
/// A track as the library knows it. This is a snapshot and does not follow later changes.
/// Text values are as in the tags: an empty text means there is no tag
/// </summary>
public sealed class TrackInfo
{
    /// <summary>
    /// Full path of the file
    /// </summary>
    public required string Location { get; init; }
    
    public string FileName { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string Artist { get; init; } = string.Empty;
    public string Album { get; init; } = string.Empty;
    public string AlbumArtist { get; init; } = string.Empty;
    public string Publisher { get; init; } = string.Empty;
    public string Composer { get; init; } = string.Empty;
    public string Conductor { get; init; } = string.Empty;
    public string Genre { get; init; } = string.Empty;
    public string Comment { get; init; } = string.Empty;
    public string Number { get; init; } = string.Empty;
    public string NumberOfTotal { get; init; } = string.Empty;
    public string Year { get; init; } = string.Empty;
    
    /// <summary>
    /// Seconds
    /// </summary>
    public double Duration { get; init; }
    
    /// <summary>
    /// The file has lyrics of any kind (see "IPluginTracks.ReadAsync" for the text)
    /// </summary>
    public bool HasLyrics { get; init; }
    
    public string Codec { get; init; } = string.Empty;
    public string SampleRate { get; init; } = string.Empty;
    public string Bitrate { get; init; } = string.Empty;
    public string BitrateMode { get; init; } = string.Empty;
    public string Encoder { get; init; } = string.Empty;
    public string ChannelMode { get; init; } = string.Empty;
    
    /// <summary>
    /// Bytes
    /// </summary>
    public long Size { get; init; }
    public DateTime DateCreated { get; init; }
    public DateTime DateModified { get; init; }
    
    /// <summary>
    /// 0-5
    /// </summary>
    public int TrackRating { get; init; }
    
    /// <summary>
    /// 0-5
    /// </summary>
    public int AlbumRating { get; init; }
    public bool IsFavorite { get; init; }
    public int PlayCount { get; init; }
    public DateTime? LastPlayedAt { get; init; }
    public DateTime AddedAt { get; init; }
}
