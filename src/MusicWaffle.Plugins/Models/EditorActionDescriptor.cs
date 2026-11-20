namespace MusicWaffle.Plugins.Models;

/// <summary>
/// A button on a tab of the track editor
/// </summary>
public sealed record EditorActionDescriptor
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
    /// Called on a click, on a thread pool thread; the button is disabled until the task ends. An exception is logged, nothing more
    /// </summary>
    public required Func<EditorContext, Task> Execute { get; init; }
    
    /// <summary>
    /// Asked every time the editor shows a track; null = always shown. Must be quick
    /// </summary>
    public Func<EditorContext, bool>? IsVisible { get; init; }
    
    /// <summary>
    /// Asked every time the editor shows a track; null = always enabled. Must be quick
    /// </summary>
    public Func<EditorContext, bool>? IsEnabled { get; init; }
    
    /// <summary>
    /// Buttons go from the lowest to the highest; the same order = the order they were added in
    /// </summary>
    public int Order { get; init; }
}
