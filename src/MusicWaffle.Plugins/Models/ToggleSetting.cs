namespace MusicWaffle.Plugins.Models;

/// <summary>
/// A checkbox. The value is a bool
/// </summary>
public sealed record ToggleSetting : ValueSetting
{
    public bool Default { get; init; }
}
