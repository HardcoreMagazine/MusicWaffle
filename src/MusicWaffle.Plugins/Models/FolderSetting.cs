namespace MusicWaffle.Plugins.Models;

/// <summary>
/// A folder setting: a text box with a "Browse" button that opens the application's folder dialog. The value is the path, as a string.
/// The path is not validated: the user may type anything or leave the box empty
/// </summary>
public sealed class FolderSetting : ValueSetting
{
    public string Default { get; init; } = string.Empty;
    
    /// <summary>
    /// Shown while the box is empty
    /// </summary>
    public string? Placeholder { get; init; }
}
