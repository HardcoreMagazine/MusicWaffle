using MusicWaffle.Plugins.Models;

namespace MusicWaffle.Plugins.Services;

/// <summary>
/// Settings of the plugin: values kept between runs ("settings.json" in the data folder) and the page that asks the user for them
/// </summary>
public interface IPluginSettings
{
    /// <summary>
    /// A value changed: by the plugin or by the user on the settings page. The key is passed.
    /// Raised on a thread pool thread, in order
    /// </summary>
    public event Action<string>? Changed;
    
    /// <summary>
    /// The value of the key. When there is none, or it is not a "T": the default.
    /// "T" is anything that is stored as JSON: bool, numbers, string, lists, simple classes
    /// </summary>
    public T Get<T>(string key, T defaultValue);
    
    public void Set<T>(string key, T value);
    
    public void Remove(string key);
    
    /// <summary>
    /// Declares (or replaces) the settings page. Null removes it
    /// </summary>
    public void SetPage(SettingsPage? page);
}
