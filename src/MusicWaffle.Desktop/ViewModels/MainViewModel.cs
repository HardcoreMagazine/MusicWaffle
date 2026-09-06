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
    public PlayerViewModel Player { get; } = new();

    [ObservableProperty]
    private string _windowTitle = DefaultTitle;
    
    private const string DefaultTitle = "MusicWaffle";

    public MainViewModel()
    {
        //TODO store last selected album in DB, load and populate on init
        
        // update table when files finish loading and pass them along the pipeline
        Explorer.FilesLoaded += tracks => TrackList.PopulateMainTable(tracks);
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