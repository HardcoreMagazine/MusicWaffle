namespace MusicWaffle.Plugins.Models;

/// <summary>
/// A checkbox on a tab of the track editor. Clicking it does nothing by itself: the plugin is told the choice only when the editor
/// applies its changes (Apply, Previous or Next), after the track has been written. Cancel discards the choice
/// </summary>
public sealed class EditorToggleDescriptor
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
    /// The initial state of the checkbox. Called every time the editor shows a track. Must return quickly
    /// </summary>
    public required Func<EditorContext, bool> GetValue { get; init; }
    
    /// <summary>
    /// Called on a thread pool thread after the track has been applied, with the chosen state, and only when it differs from "GetValue".
    /// By then the editor is closed or shows another track, so the "Session" of the context has ended: do not use it.
    /// An exception is only logged
    /// </summary>
    public required Func<EditorContext, bool, Task> Apply { get; init; }
    
    /// <summary>
    /// Called every time the editor shows a track. Null means always visible. Must return quickly
    /// </summary>
    public Func<EditorContext, bool>? IsVisible { get; init; }
    
    /// <summary>
    /// Called every time the editor shows a track. Null means always enabled. A disabled checkbox keeps its state and "Apply" is never called for it.
    /// Must return quickly
    /// </summary>
    public Func<EditorContext, bool>? IsEnabled { get; init; }
    
    /// <summary>
    /// Checkboxes are sorted by this value, lowest first. Checkboxes with the same value keep the order in which they were added
    /// </summary>
    public int Order { get; init; }
}
