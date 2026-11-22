using MusicWaffle.Plugins.Models;
using MusicWaffle.Plugins.Services;

namespace MusicWaffle.Desktop.Services.Plugins;

/// <summary>
/// A checkbox of the track editor and the plugin it belongs to. "Sequence" keeps the order of adding for checkboxes with the same "Order"
/// </summary>
internal sealed class PluginEditorToggleEntry
{
    public string PluginID { get; }
    public IPluginLog Log { get; }
    public EditorSlot Slot { get; }
    public EditorToggleDescriptor Toggle { get; }
    public long Sequence { get; }
    
    public PluginEditorToggleEntry(string pluginID, IPluginLog log, EditorSlot slot, EditorToggleDescriptor toggle, long sequence)
    {
        PluginID = pluginID;
        Log = log;
        Slot = slot;
        Toggle = toggle;
        Sequence = sequence;
    }
}
