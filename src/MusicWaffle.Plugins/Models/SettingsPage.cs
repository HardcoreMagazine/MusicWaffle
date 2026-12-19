namespace MusicWaffle.Plugins.Models;

/// <summary>
/// The questions a plugin asks the user. The host shows them in a window of their own (Settings > Plugins > the plugin's Settings button)
/// while the plugin is running
/// </summary>
public sealed class SettingsPage
{
    public required IReadOnlyList<SettingItem> Items { get; init; }
}
