namespace MusicWaffle.Desktop.Models.Plugins;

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
    /// Cannot run in this application: another plugin API version, an application that is too old, a permission the application does not know.
    /// Never started (and switched off)
    /// </summary>
    Incompatible
}
