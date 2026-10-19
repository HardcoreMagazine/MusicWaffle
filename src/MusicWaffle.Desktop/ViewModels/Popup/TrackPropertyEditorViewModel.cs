using System;
using System.Threading.Tasks;
using ATL;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using MusicWaffle.Core.Diagnostics;
using MusicWaffle.Desktop.Models.Messaging;
using MusicWaffle.Desktop.Services;
using Track = MusicWaffle.Desktop.Models.Player.Track;

namespace MusicWaffle.Desktop.ViewModels.Popup;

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
        // push changes from TextBox-es into model
        Track.Lyrics.Update(LyricsSynced, LyricsInfo.LyricsFormat.LRC);
        Track.Lyrics.Update(LyricsUnsynced, LyricsInfo.LyricsFormat.UNSYNCHRONIZED);
        
        // then try to push into file
        try
        {
            // pass changes upstream before attempting file write (file could be busy by Player)
            WeakReferenceMessenger.Default.Send(new TrackNotificationMessage(TrackAction.TwoStageUpdateBegin, Track));
            // write into file
            await Track.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            Log.Write(LogType.ERROR, $"[TrackPropertyEditorViewModel] Failed to write into file '{Track.FullPath}', exception: '{ex.Message}'");
        }
        finally
        {
            WeakReferenceMessenger.Default.Send(new TrackNotificationMessage(TrackAction.TwoStageUpdateEnd, Track));
        }
        
        // then push update into global library
        LibraryManagerService.SetFavorite(Track, Track.IsFavorite);
        LibraryManagerService.SetTrackRating(Track, Track.TrackRating);
        LibraryManagerService.SetAlbumRating(Track, Track.AlbumRating);
        LibraryManagerService.Merge(Track);
    }
}