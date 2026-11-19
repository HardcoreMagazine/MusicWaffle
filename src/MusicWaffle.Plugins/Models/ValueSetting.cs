namespace MusicWaffle.Plugins.Models;

/// <summary>
/// A setting the user changes: its value is kept under the key ("IPluginSettings.Get" reads it).
/// A change is saved at once, the page has no Apply button
/// </summary>
public abstract record ValueSetting : SettingItem
{
    /// <summary>
    /// Unique inside the plugin
    /// </summary>
    public required string Key { get; init; }
}
