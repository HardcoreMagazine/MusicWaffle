using MusicWaffle.Plugins.Services;

namespace MusicWaffle.Plugins;

/// <summary>
/// Everything the host gives to one plugin: every plugin gets its own instance.
/// All services exist always; a call that needs a permission the plugin has not declared throws "PluginPermissionException"
/// </summary>
public interface IPluginContext
{
    /// <summary>
    /// Raised on a thread pool thread, in order. The new language code is the same as "Language"
    /// </summary>
    public event Action<string>? LanguageChanged;
    
    /// <summary>
    /// The plugin itself, as written in its plugin.json
    /// </summary>
    public PluginInfo Info { get; }
    
    /// <summary>
    /// Folder of the plugin (the one with plugin.json): read-only for the plugin, its own files (e.g. provider definitions) are here
    /// </summary>
    public string PluginFolder { get; }
    
    /// <summary>
    /// Folder for files of the plugin (settings, caches, databases): it exists and stays between app and plugin updates
    /// </summary>
    public string DataFolder { get; }
    
    /// <summary>
    /// Language of the application, "IETF BCP 47" code ("en-001", "de-DE"...). The plugin translates its own texts
    /// </summary>
    public string Language { get; }
    
    /// <summary>
    /// Permissions granted to the plugin: the ones of plugin.json
    /// </summary>
    public IReadOnlySet<string> Permissions { get; }
    
    public IPluginLog Log { get; }
    
    /// <summary>
    /// Permission: network
    /// </summary>
    public IPluginHTTP HTTP { get; }
    
    /// <summary>
    /// Permission: playback.read
    /// </summary>
    public IPluginEvents Events { get; }
    
    /// <summary>
    /// Permission: library.read
    /// </summary>
    public IPluginLibrary Library { get; }
    
    /// <summary>
    /// Permission: tracks.read, tracks.write
    /// </summary>
    public IPluginTracks Tracks { get; }
    
    /// <summary>
    /// Permission: playback.read, playback.control
    /// </summary>
    public IPluginPlayback Playback { get; }
    
    /// <summary>
    /// Permission: playback.read, queue.control
    /// </summary>
    public IPluginQueue Queue { get; }
    
    /// <summary>
    /// Permission: radio.buffer
    /// </summary>
    public IPluginRadio Radio { get; }
    
    /// <summary>
    /// No permission needed: settings of the plugin itself
    /// </summary>
    public IPluginSettings Settings { get; }
    
    /// <summary>
    /// No permission needed: the items disappear when the plugin is stopped
    /// </summary>
    public IPluginMenu Menu { get; }
    
    /// <summary>
    /// No permission needed: the actions disappear when the plugin is stopped
    /// </summary>
    public IPluginEditor Editor { get; }
    
    /// <summary>
    /// No permission needed
    /// </summary>
    public IPluginUI UI { get; }
}
