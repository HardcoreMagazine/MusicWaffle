using System;
using System.Collections.Generic;
using MusicWaffle.Plugins;

namespace MusicWaffle.Desktop.Services.Plugins;

/// <summary>
/// The permissions of one plugin (the ones of its plugin.json) and the check every service makes
/// </summary>
internal sealed class PluginPermissions
{
    public IReadOnlySet<string> Granted { get; }
    
    public PluginPermissions(IEnumerable<string> granted)
    {
        Granted = new HashSet<string>(granted, StringComparer.Ordinal);
    }
    
    /// <summary>
    /// Throws "PluginPermissionException" when the plugin has not declared the permission
    /// </summary>
    public void Require(string permission)
    {
        if (!Granted.Contains(permission))
        {
            throw new PluginPermissionException(permission);
        }
    }
}
