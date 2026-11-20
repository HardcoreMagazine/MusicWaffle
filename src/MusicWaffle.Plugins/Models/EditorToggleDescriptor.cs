namespace MusicWaffle.Plugins.Models;

/// <summary>
/// A checkbox on a tab of the track editor. Clicking it changes nothing yet: the plugin hears the choice of the user when the
/// editor applies its changes (Apply, Previous, Next), after the track was written. Cancel throws the choice away
/// </summary>
public sealed record EditorToggleDescriptor
{
    /// <summary>
    /// Unique inside the plugin (all tabs together, buttons and checkboxes together)
    /// </summary>
    public required string ID { get; init; }
    
    /// <summary>
    /// Shown as it is: the plugin translates it
    /// </summary>
    public required string Text { get; init; }
    
    /// <summary>
    /// The state the checkbox starts with; asked every time the editor shows a track. Must be quick
    /// </summary>
    public required Func<EditorContext, bool> GetValue { get; init; }
    
    /// <summary>
    /// Called with the chosen state when it differs from "GetValue", on a thread pool thread, once the track is applied. The editor
    /// is closed or shows another track by then, so the "Session" of the context is over: do not use it. An exception is logged, nothing more
    /// </summary>
    public required Func<EditorContext, bool, Task> Apply { get; init; }
    
    /// <summary>
    /// Asked every time the editor shows a track; null = always shown. Must be quick
    /// </summary>
    public Func<EditorContext, bool>? IsVisible { get; init; }
    
    /// <summary>
    /// Asked every time the editor shows a track; null = always enabled. A disabled checkbox keeps its state and "Apply" is never called for it. Must be quick
    /// </summary>
    public Func<EditorContext, bool>? IsEnabled { get; init; }
    
    /// <summary>
    /// Checkboxes go from the lowest to the highest; the same order = the order they were added in
    /// </summary>
    public int Order { get; init; }
}
