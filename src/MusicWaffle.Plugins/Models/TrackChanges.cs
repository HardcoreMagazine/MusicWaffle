namespace MusicWaffle.Plugins.Models;

/// <summary>
/// What to change in a track. A property that is null is left as it is. An empty text removes the tag
/// </summary>
public sealed class TrackChanges
{
    public string? Title { get; init; }
    public string? Artist { get; init; }
    public string? Album { get; init; }
    public string? AlbumArtist { get; init; }
    public string? Publisher { get; init; }
    public string? Composer { get; init; }
    public string? Conductor { get; init; }
    public string? Genre { get; init; }
    public string? Comment { get; init; }
    
    /// <summary>
    /// A track number as text, for example "7". Text that is not a number is not written; the same applies to "NumberOfTotal" and "Year"
    /// </summary>
    public string? Number { get; init; }
    public string? NumberOfTotal { get; init; }
    public string? Year { get; init; }
    
    /// <summary>
    /// Plain lyrics. An empty text removes them
    /// </summary>
    public string? UnsyncedLyrics { get; init; }
    
    /// <summary>
    /// Synchronized lyrics as LRC text, one line per phrase: "[mm:ss.fff] text" ("[mm:ss.ff]" is accepted too). An empty text removes them
    /// </summary>
    public string? SyncedLyrics { get; init; }
    
    /// <summary>
    /// Maps a picture type to its new picture (added or replaced), or to null to remove it. Types that are not listed are left alone.
    /// Pictures are JPEG or PNG
    /// </summary>
    public IReadOnlyDictionary<PictureType, byte[]?>? Pictures { get; init; }
    
    /// <summary>
    /// 0 to 5. The rating and the favorite flag are kept by the library, not in the file, so they are saved only for a track the library knows
    /// </summary>
    public int? TrackRating { get; init; }
    public bool? IsFavorite { get; init; }
}
