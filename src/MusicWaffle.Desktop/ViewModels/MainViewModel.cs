using System;
using CommunityToolkit.Mvvm.ComponentModel;
using MusicWaffle.Core.Diagnostics;
using MusicWaffle.Desktop.Models.Player;
using MusicWaffle.Desktop.Services.App;
using MusicWaffle.Desktop.Services.Plugins;
using MusicWaffle.Desktop.ViewModels.Main;
using MusicWaffle.Desktop.ViewModels.Main.Body;
using PlayerService = MusicWaffle.Desktop.Services.Playback.PlayerService;

namespace MusicWaffle.Desktop.ViewModels;

internal partial class MainViewModel : ViewModelBase
{
    public BodyViewModel Body { get; }
    public PlaybackControlsViewModel PlaybackControls { get; }
    public BottomStatusBarViewModel BottomStatusBar { get; }
    public PlayerService PlayerService { get; }
    public SettingsService SettingsService { get; init; }
    public PluginManager PluginManager { get; private set; } // unclear if to use private set|init|nil set
    
    [ObservableProperty] private string _mainWindowTitle = DefaultTitle;
    private const string DefaultTitle = "MusicWaffle";
    
    public MainViewModel(SettingsService settingsService, PluginManager pluginManager, ActiveSession session)
    {
        SettingsService = settingsService;
        PluginManager = pluginManager;
        
        PlayerService = new PlayerService(settingsService);
        Body = new BodyViewModel(PlayerService, settingsService);
        PluginManager.Attach(PlayerService, Body.Queue);
        PlaybackControls = new PlaybackControlsViewModel(PlayerService, Body.Queue, settingsService);
        BottomStatusBar = new BottomStatusBarViewModel(Body.ContentTable, Body.Queue, PlayerService);
        
        Body.Navigation.TitleChanged += SetMainWindowTitle;
        
        try
        {
            // in this exact order: the volume first, then muted (while muted, a volume above 0 is forced back to 0)
            PlayerService.Volume = session.Volume;
            PlayerService.Muted = session.Muted;
            
            Body.Navigation.RestorePartial(session);
            _ = Body.Queue.RestorePartialAsync(session);
        }
        catch (Exception ex)
        {
            // session restoring must not block the startup
            Log.Write(LogType.ERROR, $"[MainViewModel] Failed to restore the session: '{ex.Message}'");
        }
    }
    
    public ActiveSession ExportActiveSession()
    {
        var session = new ActiveSession
        {
            Volume = PlayerService.Muted ? PlayerService.LastVolume : PlayerService.Volume,
            Muted = PlayerService.Muted
        };
        
        Body.Navigation.ExportPartial(session);
        Body.Queue.ExportPartial(session);
        
        return session;
    }
    
    private void SetMainWindowTitle(string? selectedNode)
    {
        MainWindowTitle = !string.IsNullOrWhiteSpace(selectedNode) ? $"{DefaultTitle} - {selectedNode}" : DefaultTitle;
    }
}