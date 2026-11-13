using System;
using System.Threading.Tasks;
using ATL;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using MusicWaffle.Core.Diagnostics;
using MusicWaffle.Desktop.Models.Messages;
using MusicWaffle.Desktop.Services;
using MusicWaffle.Desktop.Services.Formatting;
using MusicWaffle.Desktop.Services.Library;
using Track = MusicWaffle.Desktop.Models.Player.Track;

namespace MusicWaffle.Desktop.ViewModels.Dialog;

internal partial class TrackPropertyEditorViewModel : ViewModelBase
{
    /// <summary>
    /// True when anything editable differs from how the track looked when it was shown
    /// </summary>
    public bool HasChanged => !ReferenceEquals(Track.CoverArt, _baselineCover) || Describe(Track) != _baseline;
    
    [ObservableProperty] private string _title = string.Empty;
    [ObservableProperty] private string _lyricsSynced = string.Empty;
    [ObservableProperty] private string _lyricsUnsynced = string.Empty;
    [ObservableProperty] private bool _lyricDisplayModeSync = false;
    [ObservableProperty] private string _sizeNamed = string.Empty;
    [ObservableProperty] private Track[] _albumTracks = [];
    [ObservableProperty] private Track _track;
    
    private string _baseline = string.Empty;
    private byte[]? _baselineCover;
    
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
    
        // always overwritten: text left from the previous track would be saved into this one
        LyricsSynced = value.Lyrics.GetRawText(true);
        LyricsUnsynced = value.Lyrics.GetRawText(false);
        LyricDisplayModeSync = value.Lyrics.SyncedLyrics is { Count: > 0 };
    
        _baseline = Describe(value);
        _baselineCover = value.CoverArt;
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
        var saved = false;
        try
        {
            // pass changes upstream before attempting file write (file could be busy by Player)
            WeakReferenceMessenger.Default.Send(new Messages.TrackTwoStageUpdate(t, true));
            // write into file
            await t.SaveChangesAsync();
            saved = true;
        }
        catch (Exception ex)
        {
            Log.Write(LogType.ERROR, $"[TrackPropertyEditorViewModel] Failed to write into file '{t.Data.Location}', exception: '{ex.Message}'");
        }
        finally
        {
            WeakReferenceMessenger.Default.Send(new Messages.TrackTwoStageUpdate(t, false));
        }
        
        // library and views only follow a file that was actually written
        if (saved)
        {
            TrackManagerService.SetFavorite(t, t.Data.IsFavorite);
            TrackManagerService.SetTrackRating(t, t.Data.TrackRating);
            TrackManagerService.SetAlbumRating(t, t.Data.AlbumRating);
            TrackManagerService.Merge(t);
            
            // notify: item has changed
            WeakReferenceMessenger.Default.Send(new Messages.QueueRequest(t, TableAction.UpdateItem));
        }
    }
    
    private string Describe(Track track)
    {
        var lt = track.Data!;
        return string.Join('\u001f',
        [
            lt.Title,
            lt.SubTitle,
            lt.AlbumArtist,
            lt.Album,
            lt.Publisher,
            lt.Composer,
            lt.Conductor,
            lt.Genre,
            lt.Number,
            lt.NumberOfTotal,
            lt.Year,
            lt.Comment,
            lt.TrackRating,
            lt.AlbumRating,
            lt.IsFavorite,
            LyricsSynced,
            LyricsUnsynced
        ]);
    }
}