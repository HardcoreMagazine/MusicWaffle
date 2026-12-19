namespace MusicWaffle.Plugins.Models;

/// <summary>
/// The tabs of the track editor that a plugin can add buttons and checkboxes to.
/// A tab without any button or checkbox from a running plugin looks unchanged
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
