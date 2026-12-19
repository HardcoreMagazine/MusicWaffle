namespace MusicWaffle.Plugins;

/// <summary>
/// Version of the plugin contracts. Has no direct link to the application version. Only a major version of the application **may** raise it.
/// "apiVersion" in plugin.json must be equal to it. Inside one version the contracts only grow (new services, members, permissions, menu slots);
/// nothing is changed or removed. A plugin that needs something added later in the same version says so with "minAppVersion" in plugin.json.
/// Only the host implements the interfaces of the contracts; a plugin must never do so. That is what allows members to be added
/// </summary>
public static class PluginAPI
{
    public const int Version = 1;
}
