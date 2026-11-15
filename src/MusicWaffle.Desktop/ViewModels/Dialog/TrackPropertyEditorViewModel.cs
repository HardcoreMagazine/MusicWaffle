using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ATL;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using MusicWaffle.Core.Diagnostics;
using MusicWaffle.Desktop.Models.Messages;
using MusicWaffle.Desktop.Models.UI;
using MusicWaffle.Desktop.Services.Formatting;
using MusicWaffle.Desktop.Services.Library;
using Track = MusicWaffle.Desktop.Models.Player.Track;

namespace MusicWaffle.Desktop.ViewModels.Dialog;

internal partial class TrackPropertyEditorViewModel : ViewModelBase
{
    /// <summary>
    /// True when anything editable differs from how the track looked when it was shown
    /// </summary>
    public bool HasChanged => GetPictureChanges().Count > 0 
                              || Track.Data!.AlbumRating != _baselineAlbumRating 
                              || Describe(Track) != _baseline;
    
    /// <summary>
    /// Every picture type that can be written into a file (a picture ATL could not classify is never listed or touched)
    /// </summary>
    public CoverPictureType[] PictureTypes { get; } = Enum.GetValues<PictureInfo.PIC_TYPE>()
        .Where(x => x != PictureInfo.PIC_TYPE.Unsupported)
        .Select(x => new CoverPictureType(x))
        .ToArray();
    
    [ObservableProperty] private string _title = string.Empty;
    [ObservableProperty] private string _lyricsSynced = string.Empty;
    [ObservableProperty] private string _lyricsUnsynced = string.Empty;
    [ObservableProperty] private bool _lyricDisplayModeSync = false;
    [ObservableProperty] private string _sizeNamed = string.Empty;
    [ObservableProperty] private Track[] _albumTracks = [];
    [ObservableProperty] private Track _track;
    [ObservableProperty] private CoverPictureType? _selectedPictureType;
    [ObservableProperty] 
    [NotifyCanExecuteChangedFor(nameof(RemovePictureCommand))] 
    private byte[]? _selectedPicture;
    
    private string _baseline = string.Empty;
    // kept apart from the baseline: it can be changed from outside (another track of the same album was saved)
    private int _baselineAlbumRating;
    // pictures of the shown track: as the file has them, and as the editor has them now (same arrays until edited)
    private OrderedDictionary<PictureInfo.PIC_TYPE, byte[]> _filePictures = new();
    private OrderedDictionary<PictureInfo.PIC_TYPE, byte[]> _pictures = new();
    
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
        
        LoadBaseline(value);
    }
    
    partial void OnSelectedPictureTypeChanged(CoverPictureType? value)
    {
        RefreshSelectedPicture();
    }
    
    /// <summary>
    /// Adds the picture to the selected type, or replaces the one it has (written with the other changes)
    /// </summary>
    public void SetPicture(byte[] data)
    {
        if (SelectedPictureType != null)
        {
            _pictures[SelectedPictureType.Type] = data;
            PicturesChanged();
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
    
    [RelayCommand(CanExecute = nameof(CanRemovePicture))]
    private void RemovePicture()
    {
        if (SelectedPictureType != null && _pictures.Remove(SelectedPictureType.Type))
        {
            PicturesChanged();
        }
    }
    
    [RelayCommand]
    private async Task UpdateTrack()
    {
        var t = Track;
        
        // taken before anything awaits: the shown track (and its pictures) can change before the write starts
        var pictureChanges = GetPictureChanges();
        // the album rating goes to the other tracks of the album only when it was changed here
        var albumRatingChanged = t.Data.AlbumRating != _baselineAlbumRating;
        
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
            await t.SaveChangesAsync(pictureChanges);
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
            if (albumRatingChanged)
            {
                TrackManagerService.SetAlbumRating(t, t.Data.AlbumRating);
            }
            TrackManagerService.Merge(t);
            
            // notify: item has changed
            WeakReferenceMessenger.Default.Send(new Messages.QueueRequest(t, TableAction.UpdateItem));
            
            if (albumRatingChanged)
            {
                ShareAlbumRating(t);
                // the table rows of the same album follow
                WeakReferenceMessenger.Default.Send(new Messages.AlbumRatingChanged(t));
            }
            
            // the track stays shown (Previous on the first track, Next on the last): what was just written is the new baseline
            if (ReferenceEquals(t, Track))
            {
                LoadBaseline(t);
            }
        }
    }
    
    private bool CanRemovePicture() => SelectedPicture != null;
    
    private PictureInfo.PIC_TYPE GetShownType()
    {
        // the same rule the file read uses: the front cover, else the first picture
        return _pictures.ContainsKey(PictureInfo.PIC_TYPE.Front) || _pictures.Count == 0
            ? PictureInfo.PIC_TYPE.Front
            : _pictures.GetAt(0).Key;
    }
    
    private void RefreshSelectedPicture()
    {
        SelectedPicture = SelectedPictureType != null && _pictures.TryGetValue(SelectedPictureType.Type, out var data) 
            ? data 
            : null;
    }
    
    private void PicturesChanged()
    {
        SelectedPictureType?.HasPicture = _pictures.ContainsKey(SelectedPictureType.Type);
        RefreshSelectedPicture();
        
        // the preview next to the tags follows the edit
        _pictures.TryGetValue(GetShownType(), out var shown);
        Track.CoverArt = shown;
    }
    
    /// <summary>
    /// The editor holds its own snapshots of the tracks: the ones on the same album must not keep
    /// (and later write back) the old album rating
    /// </summary>
    private void ShareAlbumRating(Track source)
    {
        foreach (var mate in AlbumTracks)
        {
            if (!ReferenceEquals(mate, source) && mate.Data != null && source.Data.IsSameAlbum(mate.Data))
            {
                mate.Data.AlbumRating = source.Data.AlbumRating;
                if (ReferenceEquals(mate, Track))
                {
                    // shown right now: the stars re-read the value, and it is not a change made by the user
                    mate.RefreshData();
                    _baselineAlbumRating = mate.Data.AlbumRating;
                }
            }
        }
    }
    
    /// <summary>
    /// Types whose picture differs from the file: a picture = added or replaced, null = removed
    /// </summary>
    private Dictionary<PictureInfo.PIC_TYPE, byte[]?> GetPictureChanges()
    {
        var changes = new Dictionary<PictureInfo.PIC_TYPE, byte[]?>();
        foreach (var (type, data) in _pictures)
        {
            if (!_filePictures.TryGetValue(type, out var original) || !ReferenceEquals(original, data))
            {
                changes[type] = data;
            }
        }
        foreach (var type in _filePictures.Keys)
        {
            if (!_pictures.ContainsKey(type))
            {
                changes[type] = null;
            }
        }
        return changes;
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
            lt.IsFavorite,
            LyricsSynced,
            LyricsUnsynced
        ]);
    }
    
    /// <summary>
    /// What the shown track looks like now (tags, album rating, pictures of the file): changes are measured against it
    /// </summary>
    private void LoadBaseline(Track track)
    {
        _baseline = Describe(track);
        _baselineAlbumRating = track.Data.AlbumRating;
        
        // only the shown track's pictures are held: the others are read when the editor reaches them
        _filePictures = track.ReadPictures();
        _pictures = new OrderedDictionary<PictureInfo.PIC_TYPE, byte[]>(_filePictures);
        foreach (var type in PictureTypes)
        {
            type.HasPicture = _pictures.ContainsKey(type.Type);
        }
        
        // opens on what is displayed elsewhere: the front cover, else the first picture
        var shown = GetShownType();
        SelectedPictureType = PictureTypes.First(x => x.Type == shown);
        RefreshSelectedPicture();
    }
}