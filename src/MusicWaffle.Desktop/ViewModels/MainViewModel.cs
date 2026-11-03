using CommunityToolkit.Mvvm.ComponentModel;
using MusicWaffle.Desktop.Services;
using MusicWaffle.Desktop.ViewModels.Main;
using MusicWaffle.Desktop.ViewModels.Main.Body;

namespace MusicWaffle.Desktop.ViewModels;

internal partial class MainViewModel : ViewModelBase
{
    public BodyViewModel Body { get; }
    public PlaybackControlsViewModel PlaybackControls { get; }
    public BottomStatusBarViewModel BottomStatusBar { get; }
    public PlayerService PlayerService { get; }
    public SettingsService SettingsService { get; init; }
    
    [ObservableProperty] private string _mainWindowTitle = DefaultTitle;
    private const string DefaultTitle = "MusicWaffle";
    
    public MainViewModel(SettingsService settingsService)
    {
        SettingsService = settingsService;
        
        PlayerService = new PlayerService(settingsService);
        Body = new BodyViewModel(PlayerService, settingsService);
        PlaybackControls = new PlaybackControlsViewModel(PlayerService, Body.Queue);
        BottomStatusBar = new BottomStatusBarViewModel(Body.ContentTable, Body.Queue, PlayerService);
        
        Body.Navigation.TitleChanged += SetMainWindowTitle;
    }
    
    private void SetMainWindowTitle(string? selectedNode)
    {
        MainWindowTitle = !string.IsNullOrWhiteSpace(selectedNode) ? $"{DefaultTitle} - {selectedNode}" : DefaultTitle;
    }
}