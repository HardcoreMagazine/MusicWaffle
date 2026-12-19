namespace MusicWaffle.Plugins.Models;

/// <summary>
/// A button on a tab of the track editor
/// </summary>
public sealed class EditorActionDescriptor
{
    /// <summary>
    /// Unique within the plugin, across all tabs and across buttons and checkboxes together
    /// </summary>
    public required string ID { get; init; }
    
    /// <summary>
    /// The text shown to the user. The plugin translates it itself
    /// </summary>
    public required string Text { get; init; }
    
    /// <summary>
    /// Called on a thread pool thread when the button is clicked. The button stays disabled until the task ends. An exception is only logged
    /// </summary>
    public required Func<EditorContext, Task> Execute { get; init; }
    
    /// <summary>
    /// Called every time the editor shows a track. Null means always visible. Must return quickly
    /// </summary>
    public Func<EditorContext, bool>? IsVisible { get; init; }
    
    /// <summary>
    /// Called every time the editor shows a track. Null means always enabled. Must return quickly
    /// </summary>
    public Func<EditorContext, bool>? IsEnabled { get; init; }
    
    /// <summary>
    /// Buttons are sorted by this value, lowest first. Buttons with the same value keep the order in which they were added
    /// </summary>
    public int Order { get; init; }
}
