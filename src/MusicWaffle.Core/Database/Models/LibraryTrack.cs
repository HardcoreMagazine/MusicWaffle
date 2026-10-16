using System.ComponentModel.DataAnnotations;

namespace MusicWaffle.Core.Database.Models;

public class LibraryTrack
{
    [Key]
    public string FullPath { get; init; } = string.Empty;
    /// <summary>
    /// Hash value (full path + size + last modified)
    /// </summary>
    public string FileFingerprint { get; set; } = string.Empty;
    
    // file-derived
    public string Filename { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Artist { get; set; } = string.Empty;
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
    public string Lyrics { get; set; } = string.Empty; // flattened for search & storage
    public string Codec { get; set; } = string.Empty;
    public string SampleRate { get; set; } = string.Empty;
    public string Bitrate { get; set; } = string.Empty;
    public string BitrateMode { get; set; } = string.Empty;
    public string Encoder { get; set; } = string.Empty;
    public string ChannelMode { get; set; } = string.Empty;
    public double Duration { get; set; } = 0d;
    public long Size { get; set; } = 0;
    public string DateCreated { get; set; } = string.Empty;
    public string DateModified { get; set; } = string.Empty;
    
    // DB-only
    public int PlayCount { get; set; } = 0;
    public bool IsFavorite { get; set; } = false;
    public int TrackRating { get; set; } = 0; // 0 = unrated, 1..5
    public int AlbumRating { get; set; } = 0; // 0 = unrated, 1..5
    public DateTime? LastPlayedAt { get; set; } = null;
    public DateTime AddedAt { get; set; } = DateTime.Now;
}