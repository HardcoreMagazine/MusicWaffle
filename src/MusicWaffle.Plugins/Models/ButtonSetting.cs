namespace MusicWaffle.Plugins.Models;

/// <summary>
/// A button ("Label" is its text, "Description" is shown next to it)
/// </summary>
public sealed record ButtonSetting : SettingItem
{
    /// <summary>
    /// Called on a thread pool thread. The button is disabled until the task ends. An exception is logged, nothing more
    /// </summary>
    public required Func<Task> Execute { get; init; }
}
