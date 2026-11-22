namespace MusicWaffle.Plugins.Models;

/// <summary>
/// A list to choose one entry from. The value is the "Value" of the chosen entry (a string)
/// </summary>
public sealed record ChoiceSetting : ValueSetting
{
    public required IReadOnlyList<SettingChoice> Choices { get; init; }
    
    /// <summary>
    /// "Value" of the entry chosen until the user chooses another one
    /// </summary>
    public string Default { get; init; } = string.Empty;
}
