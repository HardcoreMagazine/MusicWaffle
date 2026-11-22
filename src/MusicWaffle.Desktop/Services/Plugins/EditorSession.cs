using System;
using System.Threading.Tasks;
using MusicWaffle.Desktop.Models.Player;
using MusicWaffle.Desktop.ViewModels.Dialog;
using MusicWaffle.Plugins.Models;
using MusicWaffle.Plugins.Services;

namespace MusicWaffle.Desktop.Services.Plugins;

/// <summary>
/// The draft of the track the editor shows: what the plugin sets lands in the editor, like typed text.
/// Valid while the editor shows the same track: after that every call throws, because the draft is not there any more
/// </summary>
internal sealed class EditorSession : IEditorSession
{
    private readonly TrackPropertyEditorViewModel _editor;
    private readonly Track _track;
    
    public EditorSession(TrackPropertyEditorViewModel editor, Track track)
    {
        _editor = editor;
        _track = track;
    }
    
    public Task<string?> GetFieldAsync(EditorField field)
    {
        return PluginUIThread.RunAsync(() =>
        {
            EnsureCurrent();
            
            var data = _track.Data!;
            return field switch
            {
                EditorField.Title => data.Title,
                EditorField.Artist => data.SubTitle,
                EditorField.Album => data.Album,
                EditorField.AlbumArtist => data.AlbumArtist,
                EditorField.Publisher => data.Publisher,
                EditorField.Composer => data.Composer,
                EditorField.Conductor => data.Conductor,
                EditorField.Genre => data.Genre,
                EditorField.Comment => data.Comment,
                EditorField.Number => data.Number,
                EditorField.NumberOfTotal => data.NumberOfTotal,
                EditorField.Year => data.Year,
                EditorField.UnsyncedLyrics => _editor.LyricsUnsynced,
                EditorField.SyncedLyrics => _editor.LyricsSynced,
                _ => throw new ArgumentOutOfRangeException(nameof(field), field, null)
            };
        })!;
    }
    
    public Task SetFieldAsync(EditorField field, string? value)
    {
        var text = value ?? string.Empty;
        
        return PluginUIThread.RunAsync(() =>
        {
            EnsureCurrent();
            
            var data = _track.Data!;
            var isTag = true;
            switch (field)
            {
                case EditorField.Title:
                    data.Title = text;
                    break;
                case EditorField.Artist:
                    data.SubTitle = text;
                    break;
                case EditorField.Album:
                    data.Album = text;
                    break;
                case EditorField.AlbumArtist:
                    data.AlbumArtist = text;
                    break;
                case EditorField.Publisher:
                    data.Publisher = text;
                    break;
                case EditorField.Composer:
                    data.Composer = text;
                    break;
                case EditorField.Conductor:
                    data.Conductor = text;
                    break;
                case EditorField.Genre:
                    data.Genre = text;
                    break;
                case EditorField.Comment:
                    data.Comment = text;
                    break;
                case EditorField.Number:
                    data.Number = text;
                    break;
                case EditorField.NumberOfTotal:
                    data.NumberOfTotal = text;
                    break;
                case EditorField.Year:
                    data.Year = text;
                    break;
                case EditorField.UnsyncedLyrics:
                    _editor.LyricsUnsynced = text;
                    isTag = false;
                    break;
                case EditorField.SyncedLyrics:
                    _editor.LyricsSynced = text;
                    isTag = false;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(field), field, null);
            }
            
            // LibraryTrack does not notify about its changes: the text boxes re-read it
            if (isTag)
            {
                _track.RefreshData();
            }
        });
    }
    
    public Task<byte[]?> GetPictureAsync(PictureType type)
    {
        return PluginUIThread.RunAsync(() =>
        {
            EnsureCurrent();
            return _editor.GetPicture(PluginMapper.ToATLPictureType(type));
        })!;
    }
    
    public Task SetPictureAsync(PictureType type, byte[]? picture)
    {
        return PluginUIThread.RunAsync(() =>
        {
            EnsureCurrent();
            _editor.SetPicture(PluginMapper.ToATLPictureType(type), picture);
        });
    }
    
    private void EnsureCurrent()
    {
        if (_editor.IsReleased || !ReferenceEquals(_editor.Track, _track))
        {
            throw new InvalidOperationException("The editor shows another track now (or is closed)");
        }
    }
}
