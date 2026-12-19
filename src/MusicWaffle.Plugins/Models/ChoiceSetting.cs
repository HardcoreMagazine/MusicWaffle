namespace MusicWaffle.Plugins.Models;

/// <summary>
/// A list to choose one entry from. The value is the "Value" of the chosen entry (a string)
/// </summary>
public sealed class ChoiceSetting : ValueSetting
{
    public required IReadOnlyList<SettingChoice> Choices { get; init; }
    
    /// <summary>
    /// The "Value" of the entry that is selected until the user picks another one
    /// </summary>
    public string Default { get; init; } = string.Empty;
}
