using CommunityToolkit.Mvvm.ComponentModel;
using MusicWaffle.Desktop.Models;
using System.Collections.ObjectModel;
using System.Linq;

namespace MusicWaffle.Desktop.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    [ObservableProperty]
    private ObservableCollection<Track> _tracks = [];

    [ObservableProperty]
    private ObservableCollection<Track> _playerQuery = [];

    [ObservableProperty]
    private Track _selectedTrack; //TODO fallback values if not selected
    
    [ObservableProperty]
    private double _selectedTrackPlaytime;

    public MainViewModel()
    {
        // Init with sample data
        InitializeSampleData();
    }

    private void InitializeSampleData()
    {
        Tracks.Add(new Track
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

        Tracks.Add(new Track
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

        Tracks.Add(new Track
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

        Tracks.Add(new Track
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

        _selectedTrack = _tracks.First();
        _selectedTrackPlaytime = 30d;
        
        _playerQuery = new ObservableCollection<Track>(_tracks);
    }
}