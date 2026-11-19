using MusicWaffle.Plugins.Models;

namespace MusicWaffle.Plugins.Services;

/// <summary>
/// Items in the menus of the application. The items are removed when the plugin is stopped
/// </summary>
public interface IPluginMenu
{
    /// <summary>
    /// Throws ArgumentException when the item is not usable (no ID, no text, no action and no children)
    /// or the plugin has an item with this ID already
    /// </summary>
    public void Add(MenuSlot slot, MenuItemDescriptor item);
    
    /// <summary>
    /// Does nothing when the plugin has no such item
    /// </summary>
    public void Remove(string id);
}
