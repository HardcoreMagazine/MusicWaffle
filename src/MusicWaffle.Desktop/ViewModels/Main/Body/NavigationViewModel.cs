using System;
using MusicWaffle.Desktop.Models.Settings;
using MusicWaffle.Desktop.Models.UI;
using MusicWaffle.Desktop.Services;
using MusicWaffle.Desktop.ViewModels.Main.FileManagement;

namespace MusicWaffle.Desktop.ViewModels.Main.Body;

internal partial class NavigationViewModel : ViewModelBase
{
    public event Action<string?>? TitleChanged;
    public event Action<NavigationTarget>? TargetSelected;
    public FileExplorerViewModel Explorer { get; }
    public AppSettings.GUISettings GUISettings => SettingsService.Live.GUI;
    
    private SettingsService SettingsService { get; init; }
    private NavigationTarget? _currentTarget;
    
    public NavigationViewModel(SettingsService settingsService)
    {
        SettingsService = settingsService;
        Explorer = new FileExplorerViewModel();
    }
    
    public void Navigate(NavigationTarget target, string? title)
    {
        if (target != _currentTarget)
        {
            Show(target, title);
        }
    }
    
    public void NavigateToFolder(FileNodeViewModel folder)
    {
        Show(NavigationTarget.LocalComputer, folder.Name);
    }
    
    private void Show(NavigationTarget target, string? title)
    {
        _currentTarget = target;
        TitleChanged?.Invoke(title);
        TargetSelected?.Invoke(target);
    }
}