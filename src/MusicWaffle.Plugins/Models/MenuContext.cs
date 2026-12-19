namespace MusicWaffle.Plugins.Models;

/// <summary>
/// What the menu was opened on
/// </summary>
public sealed class MenuContext
{
    public required MenuSlot Slot { get; init; }
    
    /// <summary>
    /// The items the menu was opened on (see "MenuSlot" for what each slot gives). When several rows of a table or of the queue are selected,
    /// this holds all of them in the order shown on screen, but only for menu items that allow it ("MenuItemDescriptor.AllowMultiple")
    /// </summary>
    public IReadOnlyList<MediaItemInfo> Items { get; init; } = [];
    
    /// <summary>
    /// The library data of those "Items" that are tracks
    /// </summary>
    public IReadOnlyList<TrackInfo> Tracks { get; init; } = [];
}
