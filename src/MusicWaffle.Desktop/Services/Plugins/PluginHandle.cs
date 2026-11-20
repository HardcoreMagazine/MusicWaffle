using MusicWaffle.Plugins;

namespace MusicWaffle.Desktop.Services.Plugins;

/// <summary>
/// A plugin found on disk and its state. Changed by "PluginManager" only
/// </summary>
internal sealed class PluginHandle
{
    public required PluginManifest Manifest { get; init; }
    public required string Folder { get; init; }
    public PluginStatus Status { get; set; } = PluginStatus.Disabled;
    
    /// <summary>
    /// Why the plugin is Faulted or Incompatible
    /// </summary>
    public string? StatusReason { get; set; }
    
    /// <summary>
    /// Flag: the user has enabled the plugin. A plugin that fails to start while the application starts is set to false (and saved);
    /// one that fails after the user switched it on keeps the flag until the next start of the application
    /// </summary>
    public bool IsEnabled { get; set; }
    
    public IPlugin? Instance { get; set; }
    public PluginLoadContext? LoadContext { get; set; }
    
    /// <summary>
    /// What the plugin was given: exists while the plugin is started (or starting)
    /// </summary>
    public PluginContext? Context { get; set; }
}
