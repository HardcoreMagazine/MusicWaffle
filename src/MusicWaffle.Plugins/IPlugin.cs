namespace MusicWaffle.Plugins;

/// <summary>
/// Entry point of a plugin. The entry assembly must contain exactly one public, non-abstract class that implements it
/// and has a public parameterless constructor
/// </summary>
public interface IPlugin
{
    /// <summary>
    /// Called once when the plugin starts, either at app start-up or when the user enables it.
    /// The host waits 10 seconds for it, so move long work to a background task
    /// </summary>
    public Task InitializeAsync(IPluginContext context, CancellationToken cancellationToken);
    
    /// <summary>
    /// Called when the app exits or the user disables the plugin, and also after an "InitializeAsync" that failed or timed out,
    /// so it must cope with a half-initialized plugin. The host waits 5 seconds for it. Stop all background work here:
    /// the plugin is unloaded as soon as this returns.
    /// On app exit this runs on the window thread, so a host call that needs the window hangs until the 5 seconds are over
    /// and freezes the window. Clean up only the plugin's own things here
    /// </summary>
    public Task ShutdownAsync();
}
