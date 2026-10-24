using System;
using MusicWaffle.Desktop.Models.UI;
using MusicWaffle.Desktop.ViewModels.Main.FileManagement;

namespace MusicWaffle.Desktop.ViewModels.Main.Body;

internal partial class NavigationViewModel : ViewModelBase
{
    public event Action<string?>? TitleChanged;
    public event Action<NavigationTarget>? TargetSelected;
    
    public FileExplorerViewModel Explorer { get; }

    private NavigationTarget? _currentTarget;
    
    public NavigationViewModel()
    {
        Explorer = new  FileExplorerViewModel();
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
        Explorer.SelectedNode = folder;
        Show(NavigationTarget.LocalComputer, folder.Name);
    }
    
    private void Show(NavigationTarget target, string? title)
    {
        _currentTarget = target;
        TitleChanged?.Invoke(title);
        TargetSelected?.Invoke(target);
    }
}