using CommunityToolkit.Mvvm.ComponentModel;
using MusicWaffle.Desktop.Models;
using System.Collections.ObjectModel;

namespace MusicWaffle.Desktop.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    [ObservableProperty]
    private ObservableCollection<Track> _tracks = new();

    [ObservableProperty]
    private Track? _selectedTrack;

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
            Duration = "1:54",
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
            Duration = "1:05",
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
            Duration = "1:51",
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
            Duration = "2:54",
            HasLyrics = "",
            PlayCount = 0,
            DateAdded = "22/02/2026 16:13"
        });
    }
}