namespace MusicWaffle.Plugins.Models;

/// <summary>
/// An entry of a "ChoiceSetting"
/// </summary>
public sealed class SettingChoice
{
    /// <summary>
    /// What is stored
    /// </summary>
    public required string Value { get; init; }
    
    /// <summary>
    /// The text shown to the user. The plugin translates it itself
    /// </summary>
    public required string Label { get; init; }
}
