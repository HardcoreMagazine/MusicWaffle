namespace MusicWaffle.Plugins.Models;

/// <summary>
/// The tabs of the track editor a plugin can put buttons and checkboxes on. A tab without a button or a checkbox of a running plugin looks as it always did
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
