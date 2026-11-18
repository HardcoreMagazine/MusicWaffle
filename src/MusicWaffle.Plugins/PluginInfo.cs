namespace MusicWaffle.Plugins;

/// <summary>
/// Description of a plugin, taken from its plugin.json
/// </summary>
public sealed record PluginInfo(string ID, string Name, string Version, string Author, string Description);
