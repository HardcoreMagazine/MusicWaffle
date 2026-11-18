using System.IO;
using MusicWaffle.Plugins;
using MusicWaffle.Plugins.Services;

namespace MusicWaffle.Desktop.Services.Plugins;

/// <summary>
/// What one plugin gets from the host
/// </summary>
internal sealed class PluginContext : IPluginContext
{
    public PluginInfo Info { get; }
    public string DataFolder { get; }
    public IPluginLog Log { get; }
    
    public PluginContext(PluginManifest manifest, string dataFolder)
    {
        Directory.CreateDirectory(dataFolder);
        
        Info = manifest.ToInfo();
        DataFolder = dataFolder;
        Log = new PluginLog(manifest.ID);
    }
}
