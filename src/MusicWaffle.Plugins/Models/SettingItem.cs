namespace MusicWaffle.Plugins.Models;

/// <summary>
/// A line of the settings page of a plugin
/// </summary>
public abstract record SettingItem
{
    /// <summary>
    /// Shown as it is: the plugin translates it
    /// </summary>
    public required string Label { get; init; }
    
    /// <summary>
    /// Smaller text under the label
    /// </summary>
    public string? Description { get; init; }
}
