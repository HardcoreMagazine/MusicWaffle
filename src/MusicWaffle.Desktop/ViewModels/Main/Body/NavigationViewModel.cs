using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MusicWaffle.Desktop.Models.Files;
using MusicWaffle.Desktop.Models.Player;
using MusicWaffle.Desktop.Models.Settings;
using MusicWaffle.Desktop.Models.UI;
using MusicWaffle.Desktop.Services.App;
using MusicWaffle.Desktop.Services.Library;
using MusicWaffle.Desktop.ViewModels.Main.FileManagement;

namespace MusicWaffle.Desktop.ViewModels.Main.Body;

internal partial class NavigationViewModel : ViewModelBase
{
    public event Action<string?>? TitleChanged;
    public event Action<NavigationTarget>? Navigated;
    public event Action<NavigationTarget>? TargetSelectionRequested;
    
    /// <summary>
    /// Nothing is open any more (the open folder was on a drive that went away): the state of a first start
    /// </summary>
    public event Action? Cleared;
    public FileExplorerViewModel Explorer { get; }
    public AppSettings.GUISettings GUISettings => SettingsService.Live.GUI;
    public bool ConfirmMoveOnDragDrop => SettingsService.Live.General.ConfirmMoveOnDragDrop;
    public string PlaylistsDirectory => SettingsService.Live.General.PlaylistsDirectory;
    
    public NavigationTarget? RestoreTarget { get; set; } // item the view selects once it is loaded (set by Restore, used once)
    
    private SettingsService SettingsService { get; init; }
    private NavigationTarget? _currentTarget;
    
    public NavigationViewModel(SettingsService settingsService)
    {
        SettingsService = settingsService;
        Explorer = new FileExplorerViewModel();
        Explorer.SelectionLost += Clear;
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
    
    /// <summary>
    /// Moves the files of the tracks into the folder (library, queue and playlists follow)
    /// </summary>
    /// <param name="resolve">Answers what to do with a file name that is taken in the folder (and whether it is so for the rest)</param>
    public Task MoveTracksAsync(IReadOnlyList<Track> tracks, string directory, Func<string, Task<(FileCollision Choice, bool ApplyToAll)>> resolve)
    {
        return TrackMoveService.MoveAsync(tracks, directory, SettingsService.Live.General.PlaylistsDirectory, resolve);
    }
    
    /// <summary>
    /// Moves the files dropped from outside into the folder (library, queue and playlists follow the tracks)
    /// </summary>
    /// <param name="resolve">Answers what to do with a file name that is taken in the folder (and whether it is so for the rest)</param>
    public Task<int> MoveFilesAsync(DroppedFiles files, string directory, Func<string, Task<(FileCollision Choice, bool ApplyToAll)>> resolve)
    {
        return DroppedFilesMoveService.MoveAsync(files, directory, PlaylistsDirectory, resolve);
    }
    
    private void Show(NavigationTarget target, string? title)
    {
        _currentTarget = target;
        TitleChanged?.Invoke(title);
        Navigated?.Invoke(target);
    }
    
    private void Clear()
    {
        _currentTarget = null;
        TitleChanged?.Invoke(null);
        Cleared?.Invoke();
    }
}