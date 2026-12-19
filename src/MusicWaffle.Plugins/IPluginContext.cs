using MusicWaffle.Plugins.Services;

namespace MusicWaffle.Plugins;

/// <summary>
/// Everything the host gives to one plugin; every plugin gets its own instance.
/// All services are always present. A call that needs a permission the plugin has not declared throws "PluginPermissionException"
/// </summary>
public interface IPluginContext
{
    /// <summary>
    /// Raised when the application language changes, on a thread pool thread and in order.
    /// The argument is the new language code, the same value "Language" then returns
    /// </summary>
    public event Action<string>? LanguageChanged;
    
    /// <summary>
    /// The plugin itself, as written in its plugin.json
    /// </summary>
    public PluginInfo Info { get; }
    
    /// <summary>
    /// The plugin's own folder, the one that holds plugin.json. It is read-only for the plugin and contains its own files, such as provider definitions
    /// </summary>
    public string PluginFolder { get; }
    
    /// <summary>
    /// The plugin's folder for its own data, such as settings, caches and databases. It already exists and is kept across app and plugin updates
    /// </summary>
    public string DataFolder { get; }
    
    /// <summary>
    /// The application's language as an IETF BCP 47 code ("en-001", "de-DE", ...). The plugin translates its own texts
    /// </summary>
    public string Language { get; }
    
    /// <summary>
    /// The permissions granted to the plugin, as listed in its plugin.json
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
