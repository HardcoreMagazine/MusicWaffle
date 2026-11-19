using MusicWaffle.Plugins.Models;

namespace MusicWaffle.Plugins.Services;

/// <summary>
/// Buttons in the track editor. The buttons are removed when the plugin is stopped
/// </summary>
public interface IPluginEditor
{
    /// <summary>
    /// Throws ArgumentException when the action is not usable (no ID, no text, no action) or the plugin has an action with this ID already
    /// </summary>
    public void AddAction(EditorSlot slot, EditorActionDescriptor action);
    
    /// <summary>
    /// Does nothing when the plugin has no such action
    /// </summary>
    public void RemoveAction(string id);
}
