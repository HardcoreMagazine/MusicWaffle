namespace MusicWaffle.Plugins.Models;

/// <summary>
/// An entry of a "ChoiceSetting"
/// </summary>
public sealed record SettingChoice
{
    /// <summary>
    /// What is stored
    /// </summary>
    public required string Value { get; init; }
    
    /// <summary>
    /// What is shown: the plugin translates it
    /// </summary>
    public required string Label { get; init; }
}
