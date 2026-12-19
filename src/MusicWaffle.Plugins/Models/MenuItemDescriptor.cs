namespace MusicWaffle.Plugins.Models;

/// <summary>
/// One menu item. It either has an action or has child items (one level deep)
/// </summary>
public sealed class MenuItemDescriptor
{
    /// <summary>
    /// Unique within the plugin, across all slots
    /// </summary>
    public required string ID { get; init; }
    
    /// <summary>
    /// The text shown to the user. The plugin translates it itself
    /// </summary>
    public required string Text { get; init; }
    
    /// <summary>
    /// Called on a thread pool thread when the item is clicked. An exception is only logged.
    /// Null for an item that only holds "Children"
    /// </summary>
    public Func<MenuContext, Task>? Execute { get; init; }
    
    /// <summary>
    /// Called every time the menu opens, and used instead of "Text" when set (for example "Start recording" or "Stop recording (03:12)").
    /// Must return quickly
    /// </summary>
    public Func<MenuContext, string>? GetText { get; init; }
    
    /// <summary>
    /// Called every time the menu opens. Null means always visible. Must return quickly
    /// </summary>
    public Func<MenuContext, bool>? IsVisible { get; init; }
    
    /// <summary>
    /// Called every time the menu opens. Null means always enabled. Must return quickly
    /// </summary>
    public Func<MenuContext, bool>? IsEnabled { get; init; }
    
    /// <summary>
    /// Items are sorted by this value, lowest first. Items with the same value keep the order in which they were added
    /// </summary>
    public int Order { get; init; }
    
    /// <summary>
    /// Whether the item can work on several items at once. False (the default): the item is hidden when the menu is opened
    /// on a selection of several rows of a table or of the queue. True: "MenuContext.Items" and "Tracks" hold all of them, in the order shown on screen.
    /// Each child item has its own flag
    /// </summary>
    public bool AllowMultiple { get; init; }
    
    /// <summary>
    /// A submenu. Its items need no "Order" (the list order is used) and have no children of their own
    /// </summary>
    public IReadOnlyList<MenuItemDescriptor>? Children { get; init; }
}
