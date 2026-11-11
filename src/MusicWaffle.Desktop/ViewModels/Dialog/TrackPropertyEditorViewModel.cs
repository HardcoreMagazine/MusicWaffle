using System;
using System.Threading.Tasks;
using ATL;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using MusicWaffle.Core.Diagnostics;
using MusicWaffle.Desktop.Models.Messages;
using MusicWaffle.Desktop.Services;
using Track = MusicWaffle.Desktop.Models.Player.Track;

namespace MusicWaffle.Desktop.ViewModels.Dialog;

internal partial class TrackPropertyEditorViewModel : ViewModelBase
{
    [ObservableProperty] private string _title = string.Empty;
    [ObservableProperty] private string _lyricsSynced = string.Empty;
    [ObservableProperty] private string _lyricsUnsynced = string.Empty;
    [ObservableProperty] private bool _lyricDisplayModeSync = false;
    [ObservableProperty] private string _sizeNamed = string.Empty;
    [ObservableProperty] private Track[] _albumTracks = [];
    [ObservableProperty] private Track _track;
    
    /// <summary>
    /// Every passed track must have: Inaccessible == false, Data != null, Lyrics != null
    /// </summary>
    public TrackPropertyEditorViewModel(Track[] albumTracks, Track targetTrack)
    {
        Track = targetTrack;
        AlbumTracks = albumTracks;
    }
    
    partial void OnTrackChanged(Track value)
    {
        Title = !string.IsNullOrWhiteSpace(value.Data.Title) 
            ? value.Data.Title 
            : value.Data.Filename;
        SizeNamed = BytesConverterService.BytesToNamedString(value.Data.Size);
        
        if (value.Lyrics.SyncedLyrics is { Count: > 0 })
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
        var t = Track;
        
        // push changes from TextBox-es into model
        t.Lyrics.Update(LyricsSynced, LyricsInfo.LyricsFormat.LRC);
        t.Lyrics.Update(LyricsUnsynced, LyricsInfo.LyricsFormat.UNSYNCHRONIZED);
        
        // then try to push into file
        try
        {
            // pass changes upstream before attempting file write (file could be busy by Player)
            WeakReferenceMessenger.Default.Send(new Messages.TrackTwoStageUpdate(t, true));
            // write into file
            await t.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            Log.Write(LogType.ERROR, $"[TrackPropertyEditorViewModel] Failed to write into file '{t.Data.Location}', exception: '{ex.Message}'");
        }
        finally
        {
            WeakReferenceMessenger.Default.Send(new Messages.TrackTwoStageUpdate(t, false));
        }
        
        // then push update into global library
        LibraryTrackManagerService.SetFavorite(t, t.Data.IsFavorite);
        LibraryTrackManagerService.SetTrackRating(t, t.Data.TrackRating);
        LibraryTrackManagerService.SetAlbumRating(t, t.Data.AlbumRating);
        LibraryTrackManagerService.Merge(t);
        
        // notify queue: item has changed
        WeakReferenceMessenger.Default.Send(new Messages.QueueRequest(t, TableToQueueAction.Update));
    }
}