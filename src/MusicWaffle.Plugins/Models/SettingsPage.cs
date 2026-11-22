namespace MusicWaffle.Plugins.Models;

/// <summary>
/// What the plugin wants to be asked about:
/// the host shows it in a window of its own (Settings -> Plugins -> the Settings button of the plugin)
/// while the plugin is running
/// </summary>
public sealed record SettingsPage
{
    public required IReadOnlyList<SettingItem> Items { get; init; }
}
