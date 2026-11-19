namespace MusicWaffle.Plugins;

/// <summary>
/// Version of the plugin contracts. It is the major version of the application: application 1.x.x runs every plugin built for API 1,
/// application 2.0.0 runs plugins built for API 2. "apiVersion" in plugin.json must be equal to it.
/// Inside one version the contracts only grow (new services, members, permissions, menu slots); nothing is changed or removed.
/// A plugin that needs something added later in the same version says so with "minAppVersion" in plugin.json.
/// The interfaces of the contracts are implemented by the host only: a plugin must never implement them (that is how members can be added)
/// </summary>
public static class PluginAPI
{
    public const int Version = 1;
}
