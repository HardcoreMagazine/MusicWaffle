using MusicWaffle.Plugins.Models;

namespace MusicWaffle.Plugins.Services;

/// <summary>
/// Buttons and checkboxes in the track editor. They are removed when the plugin is stopped
/// </summary>
public interface IPluginEditor
{
    /// <summary>
    /// Throws ArgumentException when the action is not usable (no ID, no text, no action) or the plugin has an action or a checkbox with this ID already
    /// </summary>
    public void AddAction(EditorSlot slot, EditorActionDescriptor action);
    
    /// <summary>
    /// Does nothing when the plugin has no such action
    /// </summary>
    public void RemoveAction(string id);
    
    /// <summary>
    /// Throws ArgumentException when the checkbox is not usable (no ID, no text, no "GetValue", no "Apply") or the plugin has an action or a checkbox with this ID already
    /// </summary>
    public void AddToggle(EditorSlot slot, EditorToggleDescriptor toggle);
    
    /// <summary>
    /// Does nothing when the plugin has no such checkbox
    /// </summary>
    public void RemoveToggle(string id);
}
