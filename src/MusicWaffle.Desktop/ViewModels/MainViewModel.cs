using MusicWaffle.Desktop.Models;
using MusicWaffle.Desktop.ViewModels.FileManagement;
using MusicWaffle.Desktop.ViewModels.Playback;

namespace MusicWaffle.Desktop.ViewModels;

internal partial class MainViewModel : ViewModelBase
{
    public FileExplorerViewModel Explorer { get; } = new();
    public TrackListViewModel TrackList { get; } = new();
    public PlayerViewModel Player { get; } = new();

    public MainViewModel()
    {
        //TODO store last selected album in DB, load and populate on init
        
        // update table when files finish loading and pass them along the pipeline
        Explorer.FilesLoaded += tracks => TrackList.PopulateMainTable(tracks);
    }
    
    // ------ V-VM click handlers, exposed to outside ------ //
    
    public void MainTableRowOnDoubleClick(Track? track)
    {
        if (track != null)
        {
            Player.BuildQueue(TrackList.SortedActiveAlbum, track);
            Player.SetActiveTrack(track);
        }
        //TODO auto-scroll 'upcoming tracks' to current active item
    }
    
    public void QueueItemOnDoubleClick(Track? track)
    {
        if (track != null)
        {
            Player.SetActiveTrack(track);
        }
    }
}