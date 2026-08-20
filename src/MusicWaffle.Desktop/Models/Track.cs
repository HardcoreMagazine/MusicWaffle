using CommunityToolkit.Mvvm.ComponentModel;

namespace MusicWaffle.Desktop.Models;

public partial class Track : ObservableObject
{
    [ObservableProperty]
    private bool _isActive;
    
    [ObservableProperty]
    private string _filename;

    [ObservableProperty]
    private string _title = string.Empty;

    [ObservableProperty]
    private string _artist = string.Empty;

    [ObservableProperty]
    private string _album = string.Empty;

    [ObservableProperty]
    private double _duration;

    [ObservableProperty]
    private string _hasLyrics = string.Empty;

    [ObservableProperty]
    private int _playCount;

    [ObservableProperty]
    private string _dateAdded = string.Empty;
}