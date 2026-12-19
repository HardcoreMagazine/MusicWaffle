namespace MusicWaffle.Plugins.Models;

/// <summary>
/// A text box. The value is a string
/// </summary>
public sealed class TextSetting : ValueSetting
{
    public string Default { get; init; } = string.Empty;
    
    /// <summary>
    /// Shown while the box is empty
    /// </summary>
    public string? Placeholder { get; init; }
    
    /// <summary>
    /// The typed characters are hidden (for a key or a password), but the value is stored as plain text in the plugin's data folder
    /// </summary>
    public bool IsSecret { get; init; }
}
