namespace MusicWaffle.Plugins.Models;

/// <summary>
/// What the menu was opened on
/// </summary>
public sealed record MenuContext
{
    public required MenuSlot Slot { get; init; }
    
    /// <summary>
    /// The items the menu is about (see "MenuSlot" for each slot)
    /// </summary>
    public IReadOnlyList<MediaItemInfo> Items { get; init; } = [];
    
    /// <summary>
    /// Library data of the tracks among "Items"
    /// </summary>
    public IReadOnlyList<TrackInfo> Tracks { get; init; } = [];
}
