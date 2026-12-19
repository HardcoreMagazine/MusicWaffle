namespace MusicWaffle.Plugins.Models;

/// <summary>
/// A button ("Label" is its text, "Description" is shown next to it)
/// </summary>
public sealed class ButtonSetting : SettingItem
{
    /// <summary>
    /// Called on a thread pool thread. The button stays disabled until the task ends. An exception is only logged
    /// </summary>
    public required Func<Task> Execute { get; init; }
}
