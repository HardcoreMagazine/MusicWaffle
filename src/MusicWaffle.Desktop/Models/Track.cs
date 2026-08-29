using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;

namespace MusicWaffle.Desktop.Models;

public partial class Track : ObservableObject
{
    [ObservableProperty]
    private bool _isActive = false;

    [ObservableProperty]
    private string _fullPath = string.Empty;

    [ObservableProperty]
    private string _filename = string.Empty;

    [ObservableProperty]
    private string _title = string.Empty;

    [ObservableProperty]
    private string _artist = string.Empty;

    [ObservableProperty]
    private string _album = string.Empty;

    [ObservableProperty]
    private double _duration = 0d;

    [ObservableProperty]
    private string _hasLyrics = string.Empty; // either "Y(S)" or "Y(U)" or "N" or ""
    
    [ObservableProperty]
    private string _lyrics = string.Empty; // actual text

    [ObservableProperty]
    private int _playCount = 0;

    [ObservableProperty]
    private string _dateCreated = string.Empty;
    
    [ObservableProperty]
    private long _size = 0l;

    public Track(FileInfo file)
    {
        var track = new ATL.Track(file.FullName);
        
        _fullPath = file.FullName;
        _filename = file.Name;
        _title = track.Title;
        _artist = track.Artist;
        // _album = !string.IsNullOrWhiteSpace(track.Album) 
        //     ? track.Album 
        //     : file.Directory.Name;
        _album = track.Album; //TODO which logic to use? 
        _duration = track.DurationMs / 1000d;
        _hasLyrics = ""; //TODO complex generation logic
        _lyrics = "No Lyrics";
        _playCount = 0; //TODO local DB-linked property 
        _dateCreated = file.CreationTime.ToString("g");
        _size = file.Length;
    }
}