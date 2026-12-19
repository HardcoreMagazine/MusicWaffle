namespace MusicWaffle.Plugins.Models;

/// <summary>
/// A line of the settings page of a plugin
/// </summary>
public abstract class SettingItem
{
    /// <summary>
    /// The text shown to the user. The plugin translates it itself
    /// </summary>
    public required string Label { get; init; }
    
    /// <summary>
    /// Smaller text under the label
    /// </summary>
    public string? Description { get; init; }
}
