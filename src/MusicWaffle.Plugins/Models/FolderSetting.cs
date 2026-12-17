namespace MusicWaffle.Plugins.Models;

/// <summary>
/// A folder: a text box with a "Browse" button that opens the folder dialog of the application. The value is the path, a string.
/// The path is not checked: the user may type anything, or empty the box
/// </summary>
public sealed class FolderSetting : ValueSetting
{
    public string Default { get; init; } = string.Empty;
    
    /// <summary>
    /// Shown while the box is empty
    /// </summary>
    public string? Placeholder { get; init; }
}
