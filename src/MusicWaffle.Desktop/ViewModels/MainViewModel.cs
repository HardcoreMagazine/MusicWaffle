using MusicWaffle.Desktop.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Controls.Models.TreeDataGrid;
using MusicWaffle.Desktop.ViewModels.FileManagement;

namespace MusicWaffle.Desktop.ViewModels;

internal partial class MainViewModel : ViewModelBase
{
    //TODO refactor table connection && models once navigation is fully working
    public FileExplorerViewModel Explorer { get; } = new();
    
    private void SetActiveTrack(Track track)
    {
        // set currently playing to 'inactive' state
        if (ActiveTrack is not null)
        {
            ActiveAlbum[ActiveAlbum.IndexOf(ActiveTrack)].IsActive = false;
        }
        
        // refresh ActiveTrack*
        ActiveTrack = track;
        ActiveTrackPlaytime = 0d;
        
        track.IsActive = true; // set selected track to 'active 'state in the table
        
        //TODO: queue building on double-click in album/table.
        
        // update queue:
        // Queue.Remove(track);
    }

    private void UpdateQueue(Track track)
    {
        if (Queue.Count > 0) // first launch condition check
        {
            if (Queue.Count > 1)
            {
                // new queue - otherwise 'QueuePlaytimeRemaining' doesn't update
                var newQueue = new ObservableCollection<Track>();

                var hit = false;
                foreach (var t in Queue)
                {
                    // check if we reached the element user double-clicked on
                    if (t == track)
                    {
                        hit = true;
                    }

                    // if the element was reached -> everything after, including the element would be added
                    if (hit)
                    {
                        newQueue.Add(t);
                    }
                }

                Queue = newQueue;
            }
            else
            {
                // if last element in queue ->  begin playback from time index 0 instead
                ActiveTrackPlaytime = 0d;
            }
        }
    }

    public void MainTableRowOnDoubleClick(Track? track)
    {
        if (track != null)
        {
            SetActiveTrack(track);
        }
    }

    public void QueueItemOnDoubleClick(Track? track)
    {
        if (track != null)
        {
            SetActiveTrack(track);
            
            if (Queue.Contains(track))
            {
                UpdateQueue(track);
            }
            else
            {
                // different album was selected - rebuild the queue
                //TODO queue build logic
            }
        }
    }
    
    public FlatTreeDataGridSource<Track> MainTableData { get; private set; }
    
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MainTableData))]
    [NotifyPropertyChangedFor(nameof(AlbumSuffix))]
    [NotifyPropertyChangedFor(nameof(AlbumSizeTotal))]
    [NotifyPropertyChangedFor(nameof(AlbumPlaytimeTotal))]
    private ObservableCollection<Track> _activeAlbum = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(QueuePlaytimeRemaining))]
    private ObservableCollection<Track> _queue = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ActiveAlbum))]
    private Track? _activeTrack; 
    //TODO fallback value is needed if nothing is selected (e.g. first-ever app launch)
    
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(QueuePlaytimeRemaining))]
    private double _activeTrackPlaytime; // should default to 0
    
    private string AlbumSuffix
    {
        get
        {
            return ActiveAlbum.Count == 1 ? "" : "s";
        }
    }

    public string AlbumSizeTotal
    {
        get
        {
            // TODO models, Core project....
            // var sum = _query.Sum(track => track.FilesizeMB);
            var sum = ActiveAlbum.Sum(track => 10.5d);
            return sum > 1024d ? $"{sum / 1024d:F1} GB" : $"{sum:F1} MB";
        }
    }
    
    public string AlbumPlaytimeTotal
    {
        get
        {
            var sum = ActiveAlbum.Sum(track => track.Duration);
            return Services.TimeConverterService.DoubleToTimeString(sum);
        }
    }

    public string QueuePlaytimeRemaining
    {
        get
        {
            var sum = Queue.Sum(track => track.Duration) - ActiveTrackPlaytime;
            return Services.TimeConverterService.DoubleToTimeString(sum);
        }
    }
    
    public MainViewModel()
    {
        // Init with sample data
        InitializeSampleData();
    }

    private void InitializeSampleData()
    {
        ActiveAlbum.Add(new Track
        {
            IsActive = true,
            Filename = "001. Example File.flac",
            Title = "Example Title",
            Artist = "Example Artist",
            Album = "Example Album",
            Duration = 156d,
            HasLyrics = "N",
            PlayCount = 0,
            DateAdded = "22/02/2026 16:13"
        });

        ActiveAlbum.Add(new Track
        {
            Filename = "002. Example File2.flac",
            Title = "Example Title2",
            Artist = "Example Artist",
            Album = "Example Album",
            Duration = 180d,
            HasLyrics = "Y (S)",
            PlayCount = 0,
            DateAdded = "22/02/2026 16:13"
        });

        ActiveAlbum.Add(new Track
        {
            Filename = "003. Example File3.flac",
            Title = "Example Title3",
            Artist = "Example Artist",
            Album = "Example Album",
            Duration = 86d,
            HasLyrics = "Y (U)",
            PlayCount = 1,
            DateAdded = "22/02/2026 16:13"
        });

        ActiveAlbum.Add(new Track
        {
            Filename = "004. Example File4.flac",
            Title = "Example Title4",
            Artist = "Example Artist",
            Album = "Example Album",
            Duration = 704d,
            HasLyrics = "",
            PlayCount = 0,
            DateAdded = "22/02/2026 16:13"
        });

        for (int i = 5; i <= 150; i++)
        {
            var idx = i.ToString().Length switch
            {
                1 => $"00{i}",
                2 => $"0{i}",
                _ => $"{i}"
            };
            // allows 'normal' sorting by filename
            
            ActiveAlbum.Add(new Track
            {
                Filename = $"{idx}. Example File{i}.flac",
                Title = $"Example Title{i}",
                Artist = "Example Artist",
                Album = "Example Album",
                Duration = 184d,
                HasLyrics = "",
                PlayCount = 0,
                DateAdded = "22/02/2026 16:13"
            });
        }
        
        var starWidth = new GridLength(1, GridUnitType.Star);
        MainTableData = new FlatTreeDataGridSource<Track>(ActiveAlbum)
        {
            Columns =
            {
                new TextColumn<Track, string>("Filename", x => x.Filename, starWidth),
                new TextColumn<Track, string>("Title", x => x.Title, starWidth),
                new TextColumn<Track, string>("Artist", x => x.Artist, starWidth),
                new TextColumn<Track, string>("Album", x => x.Album, starWidth),
                new TextColumn<Track, string>("Time", x 
                    => Services.TimeConverterService.DoubleToTimeString(x.Duration), starWidth),
                new TextColumn<Track, string>("Lyrics", x => x.HasLyrics, starWidth),
                new TextColumn<Track, int>("Play Count", x => x.PlayCount, starWidth),
                new TextColumn<Track, string>("Date Added", x => x.DateAdded, starWidth),
            }
        };

        // set default sorting column on startup 
        MainTableData.SortBy(MainTableData.Columns[0], ListSortDirection.Ascending);

        // set last active track
        ActiveTrack = ActiveAlbum.First();
        ActiveTrackPlaytime = 30d;
        
        Queue = new ObservableCollection<Track>(ActiveAlbum);
    }
}