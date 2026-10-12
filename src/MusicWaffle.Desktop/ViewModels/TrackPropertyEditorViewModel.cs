using System;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using ATL;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using MusicWaffle.Core.Diagnostics;
using MusicWaffle.Desktop.Models;
using MusicWaffle.Desktop.Models.Messaging;
using Track = MusicWaffle.Desktop.Models.Player.Track;

namespace MusicWaffle.Desktop.ViewModels;

internal partial class TrackPropertyEditorViewModel : ViewModelBase
{
    [ObservableProperty]
    private string _title = string.Empty;
    
    [ObservableProperty]
    private string _lyricsSynced = string.Empty;
    
    [ObservableProperty]
    private string _lyricsUnsynced = string.Empty;
    
    [ObservableProperty]
    private bool _lyricDisplayModeSync = false;
    
    [ObservableProperty]
    private string _sizeNamed = string.Empty;
    
    [ObservableProperty]
    private Track[] _albumTracks = [];
    
    [ObservableProperty]
    private Track _track;
    
    public TrackPropertyEditorViewModel(Track[] albumTracks, Track targetTrack)
    {
        Track = targetTrack;
        AlbumTracks = albumTracks;
    }
    
    partial void OnTrackChanged(Track value)
    {
        Title = !string.IsNullOrWhiteSpace(value.Title) 
            ? value.Title 
            : value.Filename;
        
        SizeNamed = Services.BytesConverterService.BytesToNamedString(value.Size);
        
        if (value.Lyrics.SyncedLyrics != null && value.Lyrics.SyncedLyrics.Count > 0)
        {
            LyricDisplayModeSync = true;
            LyricsSynced = value.Lyrics.GetRawText(true);
        }
        else
        {
            // clear state set by previous|next track
            LyricDisplayModeSync = false;
        }
        
        if (value.Lyrics.UnsyncedLyrics != null)
        {
            LyricsUnsynced = value.Lyrics.GetRawText(false);
        }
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
        Track.Lyrics.Merge(LyricsInfo.LyricsFormat.LRC, LyricsSynced);
        Track.Lyrics.Merge(LyricsInfo.LyricsFormat.UNSYNCHRONIZED, LyricsUnsynced);
        
        //TODO: low: ideally, this logic needs to be moved into local "Track" model, but for now it will live here
        if (File.Exists(Track.FullPath))
        {
            try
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
                
                atlTrack.TrackTotal = !string.IsNullOrWhiteSpace(Track.NumberOfTotal)
                    ? int.TryParse(Track.NumberOfTotal, CultureInfo.CurrentCulture, out var numberOfTotal)
                        ? numberOfTotal
                        : null
                    : null;
                
                atlTrack.Year = !string.IsNullOrWhiteSpace(Track.Year)
                    ? int.TryParse(Track.Year, CultureInfo.CurrentCulture, out var year)
                        ? year
                        : null
                    : null;
                
                if (Track.CoverArt != null && Track.CoverArt.Length > 0)
                {
                    //TODO: crit: this absolutely must be noted in the final README
                    atlTrack.EmbeddedPictures.Clear();
                    
                    var picture = PictureInfo.fromBinaryData(Track.CoverArt, PictureInfo.PIC_TYPE.Front);
                    
                    atlTrack.EmbeddedPictures.Add(picture);
                }
                
                atlTrack.Lyrics.Clear();
                foreach (var info in Track.Lyrics.GetAtlLyricsInfo())
                {
                    atlTrack.Lyrics.Add(info);
                }
                
                // pass changes upstream before attempting file write (file could be busy by Player)
                WeakReferenceMessenger.Default.Send(new TrackNotificationMessage(TrackAction.TwoStageUpdateBegin, Track));
                
                await atlTrack.SaveAsync();
            }
            catch (Exception ex)
            {
                Log.Write(LogType.ERROR,
                    $"[TrackPropertyEditorViewModel] Failed to write into file '{Track.FullPath}', exception: '{ex.Message}'");
            }
            finally
            {
                WeakReferenceMessenger.Default.Send(new TrackNotificationMessage(TrackAction.TwoStageUpdateEnd, Track));
            }
        }
    }
}