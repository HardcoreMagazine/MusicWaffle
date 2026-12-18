using MusicWaffle.Desktop.Services.Plugins;
using MusicWaffle.Plugins;

namespace MusicWaffle.Desktop.Models.Plugins;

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
    /// Flag: the user has enabled the plugin. The manager switches it off (and saves that) when the plugin is Incompatible, is not
    /// found on disk any more or fails to start: it is enabled again by hand once it is fixed
    /// </summary>
    public bool IsEnabled { get; set; }
    
    public IPlugin? Instance { get; set; }
    public PluginLoadContext? LoadContext { get; set; }
    
    /// <summary>
    /// What the plugin was given: exists while the plugin is started (or starting)
    /// </summary>
    public PluginContext? Context { get; set; }
}
