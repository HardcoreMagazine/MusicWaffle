namespace MusicWaffle.Desktop.Services.Plugins;

internal enum PluginStatus
{
    /// <summary>
    /// Found, not started: the user did not enable it, or it was stopped
    /// </summary>
    Disabled,
    /// <summary>
    /// Started: "InitializeAsync" has finished
    /// </summary>
    Running,
    /// <summary>
    /// Failed to load, to initialize, or did not answer in time: see "PluginHandle.StatusReason". The plugin is switched off then
    /// </summary>
    Faulted,
    /// <summary>
    /// Built for another version of the plugin API or for another platform: never started (and switched off)
    /// </summary>
    Incompatible
}
