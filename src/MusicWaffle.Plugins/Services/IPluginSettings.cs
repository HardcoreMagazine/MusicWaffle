using MusicWaffle.Plugins.Models;

namespace MusicWaffle.Plugins.Services;

/// <summary>
/// The plugin's settings: values that are kept between runs (in "settings.json" in the data folder) and the page that asks the user for them
/// </summary>
public interface IPluginSettings
{
    /// <summary>
    /// Raised when a value changes, whether the plugin or the user (on the settings page) changed it. The argument is the key.
    /// Raised on a thread pool thread, in order
    /// </summary>
    public event Action<string>? Changed;
    
    /// <summary>
    /// The value stored under the key, or the default when there is none or it is not a "T".
    /// "T" can be anything that is stored as JSON: bool, numbers, string, lists, simple classes
    /// </summary>
    public T Get<T>(string key, T defaultValue);
    
    public void Set<T>(string key, T value);
    
    public void Remove(string key);
    
    /// <summary>
    /// Declares (or replaces) the settings page. Null removes it
    /// </summary>
    public void SetPage(SettingsPage? page);
}
