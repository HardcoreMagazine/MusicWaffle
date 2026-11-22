using MusicWaffle.Plugins.Models;
using MusicWaffle.Plugins.Services;

namespace MusicWaffle.Desktop.Services.Plugins;

/// <summary>
/// A button of the track editor and the plugin it belongs to. "Sequence" keeps the order of adding for buttons with the same "Order"
/// </summary>
internal sealed class PluginEditorEntry
{
    public string PluginID { get; }
    public IPluginLog Log { get; }
    public EditorSlot Slot { get; }
    public EditorActionDescriptor Action { get; }
    public long Sequence { get; }
    
    public PluginEditorEntry(string pluginID, IPluginLog log, EditorSlot slot, EditorActionDescriptor action, long sequence)
    {
        PluginID = pluginID;
        Log = log;
        Slot = slot;
        Action = action;
        Sequence = sequence;
    }
}
