using System;
using MusicWaffle.Desktop.Models.Player;
using MusicWaffle.Desktop.Models.Settings;
using MusicWaffle.Desktop.Models.UI;
using MusicWaffle.Desktop.Services;
using MusicWaffle.Desktop.Services.App;
using MusicWaffle.Desktop.ViewModels.Main.FileManagement;

namespace MusicWaffle.Desktop.ViewModels.Main.Body;

internal partial class NavigationViewModel : ViewModelBase
{
    public event Action<string?>? TitleChanged;
    public event Action<NavigationTarget>? Navigated;
    public event Action<NavigationTarget>? TargetSelectionRequested;
    public NavigationTarget? RestoreTarget { get; set; } // item the view selects once it is loaded (set by Restore, used once)
    public FileExplorerViewModel Explorer { get; }
    public AppSettings.GUISettings GUISettings => SettingsService.Live.GUI;
    
    private SettingsService SettingsService { get; init; }
    private NavigationTarget? _currentTarget;
    
    public NavigationViewModel(SettingsService settingsService)
    {
        SettingsService = settingsService;
        Explorer = new FileExplorerViewModel();
    }
    
    public void ExportPartial(ActiveSession session)
    {
        session.ActiveTarget = _currentTarget;
        session.DirectoryNodes = Explorer.ExportDirectoryNodes();
    }

    public void RestorePartial(ActiveSession session)
    {
        // a folder is selected through Explorer, anything else - by the view
        Explorer.RestoreDirectoryNodes(session.DirectoryNodes);
        RestoreTarget = session.ActiveTarget;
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
    
    public void RequestTarget(NavigationTarget target)
    {
        TargetSelectionRequested?.Invoke(target);
    }
    
    private void Show(NavigationTarget target, string? title)
    {
        _currentTarget = target;
        TitleChanged?.Invoke(title);
        Navigated?.Invoke(target);
    }
}