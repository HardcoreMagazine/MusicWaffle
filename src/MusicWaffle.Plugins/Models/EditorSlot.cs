namespace MusicWaffle.Plugins.Models;

/// <summary>
/// The tabs of the track editor a plugin can put buttons on. A tab without a button of a running plugin looks as it always did
/// </summary>
public enum EditorSlot
{
    /// <summary>
    /// The tab with the tags
    /// </summary>
    Properties,
    /// <summary>
    /// The tab with the lyrics
    /// </summary>
    Lyrics,
    /// <summary>
    /// The tab with the pictures
    /// </summary>
    CoverArt
}
