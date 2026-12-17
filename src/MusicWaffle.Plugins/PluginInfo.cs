namespace MusicWaffle.Plugins;

/// <summary>
/// Description of a plugin, taken from its plugin.json
/// </summary>
public sealed class PluginInfo
{
    public string ID { get; init; }
    public string Name { get; init; }
    public string Version { get; init; }
    public string Author { get; init; }
    public string Description { get; init; }
    
    public PluginInfo(string id, string name, string version, string author, string description)
    {
        ID = id;
        Name = name;
        Version = version;
        Author = author;
        Description = description;
    }
}
