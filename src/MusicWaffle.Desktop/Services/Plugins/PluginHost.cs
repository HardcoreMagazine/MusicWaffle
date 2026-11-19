using MusicWaffle.Desktop.Services.App;
using MusicWaffle.Desktop.ViewModels.Main.Body;
using PlayerService = MusicWaffle.Desktop.Services.Playback.PlayerService;

namespace MusicWaffle.Desktop.Services.Plugins;

/// <summary>
/// The parts of the application the plugin services work with. Created once, when the application has built them
/// ("PluginManager.Attach")
/// </summary>
internal sealed class PluginHost
{
    public PlayerService Player { get; }
    public QueueViewModel Queue { get; }
    public SettingsService Settings { get; }
    public PluginEventHub Events { get; }
    
    public PluginHost(PlayerService player, QueueViewModel queue, SettingsService settings)
    {
        Player = player;
        Queue = queue;
        Settings = settings;
        Events = new PluginEventHub(player, queue);
    }
}
