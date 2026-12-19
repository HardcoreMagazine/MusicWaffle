namespace MusicWaffle.Plugins.Models;

/// <summary>
/// What to change in a track: a property that is null stays as it is.
/// A text that is empty removes the tag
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
    /// A number: "7". Text that is not a number is not written (the same goes for "NumberOfTotal" and "Year")
    /// </summary>
    public string? Number { get; init; }
    public string? NumberOfTotal { get; init; }
    public string? Year { get; init; }
    
    /// <summary>
    /// Plain lyrics. An empty text removes them
    /// </summary>
    public string? UnsyncedLyrics { get; init; }
    
    /// <summary>
    /// Synchronized lyrics as LRC text, one line per phrase: "[mm:ss.fff] text" ("[mm:ss.ff]" is read as well). An empty text removes them
    /// </summary>
    public string? SyncedLyrics { get; init; }
    
    /// <summary>
    /// Picture type -> new picture (added or replaced) or null (removed); the types that are not listed are not touched.
    /// The picture is JPEG or PNG
    /// </summary>
    public IReadOnlyDictionary<PictureType, byte[]?>? Pictures { get; init; }
    
    /// <summary>
    /// 0-5. The library keeps the rating and the favorite flag, not the file: they are saved only for a track the library knows
    /// </summary>
    public int? TrackRating { get; init; }
    public bool? IsFavorite { get; init; }
}
