using MusicWaffle.Plugins.Services;

namespace MusicWaffle.Plugins;

/// <summary>
/// Everything the host gives to one plugin: every plugin gets its own instance
/// </summary>
public interface IPluginContext
{
    /// <summary>
    /// The plugin itself, as written in its plugin.json
    /// </summary>
    public PluginInfo Info { get; }
    
    /// <summary>
    /// Folder for files of the plugin (settings, caches, databases): it exists and stays between app and plugin updates
    /// </summary>
    public string DataFolder { get; }
    
    /// <summary>
    /// Writes to the application log, every line is marked with the plugin ID
    /// </summary>
    public IPluginLog Log { get; }
}
