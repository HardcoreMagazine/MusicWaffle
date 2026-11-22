namespace MusicWaffle.Plugins.Models;

/// <summary>
/// What the menu was opened on
/// </summary>
public sealed record MenuContext
{
    public required MenuSlot Slot { get; init; }
    
    /// <summary>
    /// The items the menu is about (see "MenuSlot" for each slot). A selection of several rows of a table gives several items, in the order
    /// of the table, and only to the menu items that allow it ("MenuItemDescriptor.AllowMultiple")
    /// </summary>
    public IReadOnlyList<MediaItemInfo> Items { get; init; } = [];
    
    /// <summary>
    /// Library data of the tracks among "Items"
    /// </summary>
    public IReadOnlyList<TrackInfo> Tracks { get; init; } = [];
}
