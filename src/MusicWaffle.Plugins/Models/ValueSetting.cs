namespace MusicWaffle.Plugins.Models;

/// <summary>
/// A setting the user changes. Its value is stored under the key and read with "IPluginSettings.Get".
/// A change is saved at once; the page has no Apply button
/// </summary>
public abstract class ValueSetting : SettingItem
{
    /// <summary>
    /// Unique inside the plugin
    /// </summary>
    public required string Key { get; init; }
}
