namespace MusicWaffle.Plugins.Models;

/// <summary>
/// The menus a plugin can add items to. A menu place that has no item of a running plugin looks as if it did not exist
/// </summary>
public enum MenuSlot
{
    /// <summary>
    /// The item of a table (right-click) that is a track. "MenuContext.Items" holds the row, or the selected rows when several are selected
    /// </summary>
    TrackTable,
    /// <summary>
    /// The "Auto-Tag" submenu of the track of a table: the items that fill tags and pictures from the outside.
    /// The submenu is the host's, the plugin adds its items into it. "MenuContext.Items" holds the row, or the selected rows that can be edited when several are selected
    /// </summary>
    TrackAutoTag,
    /// <summary>
    /// The item of a table that is a radio station. "MenuContext.Items" holds the row, or the selected rows when several are selected
    /// </summary>
    StationTable,
    /// <summary>
    /// The item of a table that is a playlist. "MenuContext.Items" holds the row, or the selected rows when several are selected
    /// </summary>
    PlaylistTable,
    /// <summary>
    /// An entry of the queue. "MenuContext.Items" holds the entry, or the selected entries when several are selected
    /// </summary>
    Queue,
    /// <summary>
    /// Right-click on the progress bar of the player. "MenuContext.Items" holds the active item
    /// </summary>
    PlaybackProgress,
    /// <summary>
    /// Right-click on the lyrics of the active item (not while they are edited). "MenuContext.Items" holds the active item
    /// </summary>
    Lyrics,
    /// <summary>
    /// The submenu "Tools" - "Plugins" of the window: commands that are not about an item. "MenuContext.Items" is empty
    /// </summary>
    PluginsMenu
}
