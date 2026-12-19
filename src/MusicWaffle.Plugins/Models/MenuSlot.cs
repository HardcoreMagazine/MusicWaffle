namespace MusicWaffle.Plugins.Models;

/// <summary>
/// The menus a plugin can add items to. A menu place without items from a running plugin looks as if it did not exist
/// </summary>
public enum MenuSlot
{
    /// <summary>
    /// The right-click menu of a track in a table. "MenuContext.Items" holds the clicked row, or all selected rows when several are selected
    /// </summary>
    TrackTable,
    /// <summary>
    /// The "Auto-Tag" submenu of a track in a table: items that fill in tags and pictures from an outside source.
    /// The submenu belongs to the host and the plugin adds its items to it. "MenuContext.Items" holds the clicked row,
    /// or, when several rows are selected, the selected rows that can be edited
    /// </summary>
    TrackAutoTag,
    /// <summary>
    /// The right-click menu of a radio station in a table. "MenuContext.Items" holds the clicked row, or all selected rows when several are selected
    /// </summary>
    StationTable,
    /// <summary>
    /// The right-click menu of a playlist in a table. "MenuContext.Items" holds the clicked row, or all selected rows when several are selected
    /// </summary>
    PlaylistTable,
    /// <summary>
    /// The right-click menu of an entry of the queue. "MenuContext.Items" holds the clicked entry, or all selected entries when several are selected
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
    /// The "Tools" > "Plugins" submenu of the window, for commands that are not about an item. "MenuContext.Items" is empty
    /// </summary>
    PluginsMenu
}
