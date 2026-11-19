namespace MusicWaffle.Plugins.Models;

/// <summary>
/// What the plugin wants to be asked about: the host draws it in the row of the plugin (Settings -> Plugins) while the plugin is running
/// </summary>
public sealed record SettingsPage
{
    public required IReadOnlyList<SettingItem> Items { get; init; }
}
