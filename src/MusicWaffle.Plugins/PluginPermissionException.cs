namespace MusicWaffle.Plugins;

/// <summary>
/// The plugin used a service it has no permission for: add the permission to "permissions" of plugin.json
/// </summary>
public sealed class PluginPermissionException : InvalidOperationException
{
    /// <summary>
    /// The missing permission, see "PluginPermission"
    /// </summary>
    public string Permission { get; }
    
    public PluginPermissionException(string permission) 
        : base($"The plugin has no permission '{permission}': it must be listed in \"permissions\" of plugin.json")
    {
        Permission = permission;
    }
}
