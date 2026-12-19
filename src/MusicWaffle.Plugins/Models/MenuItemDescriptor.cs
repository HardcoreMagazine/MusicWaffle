namespace MusicWaffle.Plugins.Models;

/// <summary>
/// One item of a menu: it has an action, or it has child items (one level)
/// </summary>
public sealed class MenuItemDescriptor
{
    /// <summary>
    /// Unique inside the plugin (all slots together)
    /// </summary>
    public required string ID { get; init; }
    
    /// <summary>
    /// Shown as it is: the plugin translates it
    /// </summary>
    public required string Text { get; init; }
    
    /// <summary>
    /// Called on a click, on a thread pool thread. An exception is logged, nothing more.
    /// Null for an item that only holds "Children"
    /// </summary>
    public Func<MenuContext, Task>? Execute { get; init; }
    
    /// <summary>
    /// Asked every time the menu opens, instead of "Text" ("Start recording" / "Stop recording (03:12)"). Must be quick
    /// </summary>
    public Func<MenuContext, string>? GetText { get; init; }
    
    /// <summary>
    /// Asked every time the menu opens; null = always shown. Must be quick
    /// </summary>
    public Func<MenuContext, bool>? IsVisible { get; init; }
    
    /// <summary>
    /// Asked every time the menu opens; null = always enabled. Must be quick
    /// </summary>
    public Func<MenuContext, bool>? IsEnabled { get; init; }
    
    /// <summary>
    /// Items go from the lowest to the highest; the same order = the order they were added in
    /// </summary>
    public int Order { get; init; }
    
    /// <summary>
    /// Flag: the item can work with several items at once. False (default): the item is not shown when the menu is opened on a selection
    /// of several items of a table or of the queue. True: "MenuContext.Items" and "Tracks" hold all of them, in the order shown on screen.
    /// The children of an item have a flag of their own
    /// </summary>
    public bool AllowMultiple { get; init; }
    
    /// <summary>
    /// A submenu: the items of it do not need "Order" (the order of the list is used) and have no children of their own
    /// </summary>
    public IReadOnlyList<MenuItemDescriptor>? Children { get; init; }
}
