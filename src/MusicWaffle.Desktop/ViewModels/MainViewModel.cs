using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MusicWaffle.Desktop.Models;
using MusicWaffle.Desktop.ViewModels.FileManagement;
using MusicWaffle.Desktop.ViewModels.Playback;

namespace MusicWaffle.Desktop.ViewModels;

internal partial class MainViewModel : ViewModelBase
{
    public FileExplorerViewModel Explorer { get; } = new();
    public TrackListViewModel TrackList { get; } = new();
    public PlayerViewModel Player { get; }

    [ObservableProperty]
    private string _windowTitle = DefaultTitle;
    
    private const string DefaultTitle = "MusicWaffle";

    public MainViewModel(PlayerSession session)
    {
        // in theory this could be moved even higher up, and read along with 'app settings'
        if (!Explorer.TrySetActiveNode(session.ActiveTreeNodeFullPath))
        {
            session.DismissLastActive();
        } 
        
        // update table when files finish loading and pass them along the pipeline
        Explorer.FilesLoaded += tracks =>
        {
            var list = tracks.ToList();
 
            //populate main table
            TrackList.PopulateMainTable(list);
            
            // remove outdated stuff from last session
            session.DismissLostEntries(list);
        };
        
        Player = new PlayerViewModel(session);
    }
    
    public PlayerSession ExportPlayerSession()
    {
        var currentSession = Player.ExportPartialSession();
        currentSession.ActiveTreeNodeFullPath = Explorer.SelectedNode?.FullPath ?? string.Empty;
        return currentSession;
    }
    
    [RelayCommand]
    private void SetMainWindowTitle(string? selectedNode)
    {
        WindowTitle = !string.IsNullOrWhiteSpace(selectedNode) 
            ? $"{DefaultTitle} - {selectedNode}" 
            : DefaultTitle;
    }
    
    [RelayCommand]
    private void TableRowOnDoubleClick(Track? track)
    {
        if (track != null)
        {
            Player.BuildQueue(TrackList.SortedActiveAlbum, track);
            Player.SetActiveTrack(track);
        }
    }
    
    [RelayCommand]
    private void QueueOnDoubleClick(Track? track)
    {
        if (track != null)
        {
            Player.SetActiveTrack(track);
        }
    }
}