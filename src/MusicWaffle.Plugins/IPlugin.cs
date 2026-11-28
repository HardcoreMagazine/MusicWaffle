namespace MusicWaffle.Plugins;

/// <summary>
/// Entry point of a plugin. The entry assembly must contain exactly one public, non-abstract class that implements it
/// and has a public parameterless constructor
/// </summary>
public interface IPlugin
{
    /// <summary>
    /// Called once when the plugin is started (the app is starting or the user enabled the plugin).
    /// The host waits 10 seconds for it: long work belongs to a background task
    /// </summary>
    public Task InitializeAsync(IPluginContext context, CancellationToken cancellationToken);
    
    /// <summary>
    /// Called when the app exits or the user disables the plugin (the host waits 5 seconds for it).
    /// Called after a failed or timed out "InitializeAsync" too, so it must cope with a half-initialized plugin.
    /// Stop all background work here: after it returns the plugin is unloaded.
    /// When the app exits the host waits for it on the window thread: a call to the host that needs the window
    /// hangs until the 5 seconds are over and freezes the window, so only clean up the plugin's own things here
    /// </summary>
    public Task ShutdownAsync();
}
