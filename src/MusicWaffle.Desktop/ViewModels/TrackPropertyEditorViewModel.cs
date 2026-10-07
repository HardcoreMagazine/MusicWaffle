using System;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using ATL;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Track = MusicWaffle.Desktop.Models.Track;

namespace MusicWaffle.Desktop.ViewModels;

internal partial class TrackPropertyEditorViewModel : ViewModelBase
{
    public string Title
    {
        get
        {
            return Track != null 
                ? string.IsNullOrWhiteSpace(Track.Title) 
                    ? Track.Title 
                    : Track.Filename 
                : string.Empty;
        }
    }
    
    [ObservableProperty]
    private Track[] _albumTracks = [];
    
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Title))]
    private Track _track = null;
    
    public TrackPropertyEditorViewModel(Track[] albumTracks, Track targetTrack)
    {
        Track = targetTrack;
        AlbumTracks = albumTracks;
    }
    
    [RelayCommand]
    private void PreviousTrack()
    {
        var indexCurrent = AlbumTracks.IndexOf(Track);
        if (indexCurrent - 1 >= 0)
        {
            Track = AlbumTracks[--indexCurrent];
        }
    }
    
    [RelayCommand]
    private void NextTrack()
    {
        var indexCurrent = AlbumTracks.IndexOf(Track);
        if (indexCurrent + 1 < AlbumTracks.Length)
        {
            Track = AlbumTracks[++indexCurrent];
        }
    }
    
    [RelayCommand]
    private async Task UpdateTrack()
    {
        if (File.Exists(Track.FullPath))
        {
            var atlTrack = new ATL.Track(Track.FullPath);
            
            atlTrack.Title = Track.Title;
            atlTrack.Artist = Track.Artist;
            atlTrack.Album = Track.Album;
            atlTrack.AlbumArtist = Track.AlbumArtist;
            atlTrack.Genre = Track.Genre;
            atlTrack.Publisher = Track.Publisher;
            atlTrack.Composer = Track.Composer;
            atlTrack.Conductor = Track.Conductor;
            atlTrack.Genre = Track.Genre;
            atlTrack.Comment = Track.Comment;
            
            atlTrack.TrackNumber = !string.IsNullOrWhiteSpace(Track.Number)
                ? int.TryParse(Track.Number, CultureInfo.CurrentCulture, out var number) 
                    ? number 
                    : null
                : null;
            
            atlTrack.TrackTotal = !string.IsNullOrWhiteSpace(Track.Number)
                ? int.TryParse(Track.NumberOfTotal, CultureInfo.CurrentCulture, out var numberOfTotal) 
                    ? numberOfTotal 
                    : null
                : null;
            
            atlTrack.Year = !string.IsNullOrWhiteSpace(Track.Number)
                ? int.TryParse(Track.Year, CultureInfo.CurrentCulture, out var year) 
                    ? year 
                    : null
                : null;
            
            atlTrack.EmbeddedPictures.Clear();
            
            if (Track.CoverArt != null && Track.CoverArt.Length > 0)
            {
                var picture = PictureInfo.fromBinaryData(Track.CoverArt, PictureInfo.PIC_TYPE.Front);
                atlTrack.EmbeddedPictures.Add(picture);
            }
            
            await atlTrack.SaveAsync();
        }
        // ideally, this logic needs to be moved into local "Track" model,
        // but for now it will live here
    }
}