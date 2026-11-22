using MusicWaffle.Plugins.Models;
using MusicWaffle.Plugins.Services;

namespace MusicWaffle.Desktop.Services.Plugins;

/// <summary>
/// A menu item and the plugin it belongs to. "Sequence" keeps the order of adding for items with the same "Order"
/// </summary>
internal sealed class PluginMenuEntry
{
    public string PluginID { get; }
    public IPluginLog Log { get; }
    public MenuSlot Slot { get; }
    public MenuItemDescriptor Item { get; }
    public long Sequence { get; }
    
    public PluginMenuEntry(string pluginID, IPluginLog log, MenuSlot slot, MenuItemDescriptor item, long sequence)
    {
        PluginID = pluginID;
        Log = log;
        Slot = slot;
        Item = item;
        Sequence = sequence;
    }
}
