namespace MusicWaffle.Plugins.Models;

/// <summary>
/// A text box. The value is a string
/// </summary>
public sealed record TextSetting : ValueSetting
{
    public string Default { get; init; } = string.Empty;
    
    /// <summary>
    /// Shown while the box is empty
    /// </summary>
    public string? Placeholder { get; init; }
    
    /// <summary>
    /// The characters are hidden (a key, a password). The value is stored as a plain text in the plugin's data folder
    /// </summary>
    public bool IsSecret { get; init; }
}
