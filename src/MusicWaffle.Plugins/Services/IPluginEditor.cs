using MusicWaffle.Plugins.Models;

namespace MusicWaffle.Plugins.Services;

/// <summary>
/// Buttons and checkboxes in the track editor. They are removed when the plugin is stopped
/// </summary>
public interface IPluginEditor
{
    /// <summary>
    /// Throws ArgumentException when the action is unusable (no ID, no text or no action), or when the plugin already has an action or a checkbox with this ID
    /// </summary>
    public void AddAction(EditorSlot slot, EditorActionDescriptor action);
    
    /// <summary>
    /// Does nothing when the plugin has no such action
    /// </summary>
    public void RemoveAction(string id);
    
    /// <summary>
    /// Throws ArgumentException when the checkbox is unusable (no ID, no text, no "GetValue" or no "Apply"), or when the plugin already has an action or a checkbox with this ID
    /// </summary>
    public void AddToggle(EditorSlot slot, EditorToggleDescriptor toggle);
    
    /// <summary>
    /// Does nothing when the plugin has no such checkbox
    /// </summary>
    public void RemoveToggle(string id);
}
