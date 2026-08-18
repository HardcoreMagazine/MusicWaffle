using MusicWaffle.Desktop.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using System.Collections.ObjectModel;
using System.Linq;

namespace MusicWaffle.Desktop.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AlbumSuffix))]
    [NotifyPropertyChangedFor(nameof(AlbumSizeTotal))]
    [NotifyPropertyChangedFor(nameof(AlbumPlaytimeTotal))]
    private ObservableCollection<Track> _activeAlbum = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(QueuePlaytimeRemaining))]
    private ObservableCollection<Track> _queue = [];

    [ObservableProperty]
    private Track? _activeTrack; //TODO fallback values if not selected
    
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(QueuePlaytimeRemaining))]
    private double _activeTrackPlaytime; // defaults to 0
    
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
            Filename = "01. Example File.flac",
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
            Filename = "02. Example File2.flac",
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
            Filename = "03. Example File3.flac",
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
            Filename = "04. Example File4.flac",
            Title = "Example Title4",
            Artist = "Example Artist",
            Album = "Example Album",
            Duration = 704d,
            HasLyrics = "",
            PlayCount = 0,
            DateAdded = "22/02/2026 16:13"
        });

        //TODO scrollbars...
        
        // for (int i = 5; i <= 100; i++)
        // {
        //     ActiveAlbum.Add(new Track
        //     {
        //         Filename = $"{i}. Example File{i}.flac",
        //         Title = $"Example Title{i}",
        //         Artist = "Example Artist",
        //         Album = "Example Album",
        //         Duration = 704d,
        //         HasLyrics = "",
        //         PlayCount = 0,
        //         DateAdded = "22/02/2026 16:13"
        //     });            
        // }

        ActiveTrack = ActiveAlbum.First();
        ActiveTrackPlaytime = 30d;
        Queue = new ObservableCollection<Track>(ActiveAlbum);
    }
}