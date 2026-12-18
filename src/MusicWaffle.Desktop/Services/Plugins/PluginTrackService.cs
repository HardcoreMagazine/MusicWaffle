using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using ATL;
using CommunityToolkit.Mvvm.Messaging;
using MusicWaffle.Core.Database.Library;
using MusicWaffle.Desktop.Models.Messages;
using MusicWaffle.Desktop.Models.Plugins;
using MusicWaffle.Desktop.Services.Library;
using MusicWaffle.Plugins;
using MusicWaffle.Plugins.Models;
using MusicWaffle.Plugins.Services;
using Track = MusicWaffle.Desktop.Models.Player.Track;

namespace MusicWaffle.Desktop.Services.Plugins;

/// <summary>
/// Track files for one plugin
/// </summary>
internal sealed class PluginTrackService : IPluginTracks
{
    private static readonly StringComparison SCM = OperatingSystem.IsLinux() ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
    
    // the writes of all plugins go one after another: a file is written once at a time
    private static readonly SemaphoreSlim WriteGate = new(1, 1);
    
    private readonly PluginEventHub _hub;
    private readonly PluginPermissions _permissions;
    private readonly IPluginLog _log;
    
    public PluginTrackService(PluginEventHub hub, PluginPermissions permissions, IPluginLog log)
    {
        _hub = hub;
        _permissions = permissions;
        _log = log;
    }
    
    public async Task<TrackDetails?> ReadAsync(string location, CancellationToken cancellationToken = default)
    {
        _permissions.Require(PluginPermission.TracksRead);
        ArgumentException.ThrowIfNullOrWhiteSpace(location);
        
        var opened = await OpenAsync(location, cancellationToken).ConfigureAwait(false);
        if (opened.Track is not { Data: { } data, Lyrics: { } lyrics })
        {
            return null;
        }
        
        var synced = lyrics.GetRawText(true);
        return new TrackDetails
        {
            Info = PluginMapper.ToTrackInfo(data),
            UnsyncedLyrics = lyrics.UnsyncedLyrics,
            SyncedLyrics = string.IsNullOrEmpty(synced) ? null : synced
        };
    }
    
    public async Task<IReadOnlyList<TrackPicture>> ReadPicturesAsync(string location, CancellationToken cancellationToken = default)
    {
        _permissions.Require(PluginPermission.TracksRead);
        ArgumentException.ThrowIfNullOrWhiteSpace(location);
        
        var track = (await OpenAsync(location, cancellationToken).ConfigureAwait(false)).Track;
        if (track == null)
        {
            return [];
        }
        
        return await Task.Run<IReadOnlyList<TrackPicture>>(() =>
        {
            var pictures = new List<TrackPicture>();
            foreach (var picture in track.ReadPictures())
            {
                var type = PluginMapper.ToPictureType(picture.Key);
                if (type != null)
                {
                    pictures.Add(new TrackPicture { Type = type.Value, Data = picture.Value });
                }
            }
            return pictures;
        }, cancellationToken).ConfigureAwait(false);
    }
    
    public async Task WriteAsync(string location, TrackChanges changes, CancellationToken cancellationToken = default)
    {
        _permissions.Require(PluginPermission.TracksWrite);
        ArgumentException.ThrowIfNullOrWhiteSpace(location);
        ArgumentNullException.ThrowIfNull(changes);
        
        await WriteGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            // a private copy: nothing the user sees is touched until the file is written
            var opened = await OpenAsync(location, cancellationToken).ConfigureAwait(false);
            var track = opened.Track;
            if (track is not { Inaccessible: false, Data: not null, Lyrics: not null })
            {
                throw new FileNotFoundException("The file does not exist or can not be read", location);
            }
            
            await PluginUIThread.RunAsync(() => WriteAndAnnounceAsync(track, changes, opened.InLibrary)).ConfigureAwait(false);
        }
        finally
        {
            WriteGate.Release();
        }
    }
    
    public Task<bool> SetLyricsPreviewAsync(string location, string lyrics)
    {
        _permissions.Require(PluginPermission.TracksRead);
        ArgumentException.ThrowIfNullOrWhiteSpace(location);
        ArgumentNullException.ThrowIfNull(lyrics);
        
        return PluginUIThread.RunAsync(() =>
        {
            var track = _hub.ActiveItem as Track;
            var shown = track?.Lyrics;
            
            // only the active track, and never over lyrics that are in the file
            var canSet = track is { Inaccessible: false } 
                         && shown != null 
                         && !string.IsNullOrWhiteSpace(lyrics)
                         && IsAt(track, location) 
                         && (shown.UnsyncedLyrics == null || shown.IsPreview);
            if (canSet)
            {
                shown!.SetPreview(lyrics);
            }
            return canSet;
        });
    }
    
    public Task<bool> IsLyricsPreviewAsync(string location)
    {
        _permissions.Require(PluginPermission.TracksRead);
        ArgumentException.ThrowIfNullOrWhiteSpace(location);
        
        return PluginUIThread.RunAsync(() => _hub.ActiveItem is Track { Lyrics.IsPreview: true } track && IsAt(track, location));
    }
    
    public Task<bool> ClearLyricsPreviewAsync(string location)
    {
        _permissions.Require(PluginPermission.TracksRead);
        ArgumentException.ThrowIfNullOrWhiteSpace(location);
    
        return PluginUIThread.RunAsync(() =>
        {
            if (_hub.ActiveItem is Track { Lyrics: { IsPreview: true } shown } track && IsAt(track, location))
            {
                shown.ClearPreview();
                return true;
            }
            return false;
        });
    }
    
    /// <summary>
    /// Reads the file, and takes the values the library keeps (rating, play count...) when the library knows the file.
    /// The track is null when the file does not exist or can not be read. The file is not added to the library
    /// </summary>
    private async Task<OpenedTrack> OpenAsync(string location, CancellationToken cancellationToken)
    {
        try
        {
            return await Task.Run<OpenedTrack>(() =>
            {
                var file = new FileInfo(location);
                if (!file.Exists)
                {
                    return new OpenedTrack(null, false);
                }
                
                var row = LibraryManager.Instance.GetByPath(file.FullName);
                var track = new Track(file);
                track.Hydrate(row);
                return new OpenedTrack(track, row != null);
            }, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _log.Error($"Failed to read '{location}'", ex);
            return new OpenedTrack(null, false);
        }
    }
    
    /// <summary>
    /// The same steps the editor of the application takes when it saves a track, on the UI thread: the views follow
    /// </summary>
    private static async Task<bool> WriteAndAnnounceAsync(Track track, TrackChanges changes, bool inLibrary)
    {
        Apply(track, changes);
        
        WeakReferenceMessenger.Default.Send(new Messages.TrackTwoStageUpdate(track, true));
        try
        {
            await track.SaveChangesAsync(PluginMapper.ToATLPictureChanges(changes.Pictures));
            
            // the library values (they are not in the file) and the library row: a file the library does not hold stays out of it
            if (inLibrary)
            {
                if (changes.TrackRating is { } rating)
                {
                    TrackManagerService.SetTrackRating(track, rating);
                }
                if (changes.IsFavorite is { } favorite)
                {
                    TrackManagerService.SetFavorite(track, favorite);
                }
                TrackManagerService.Merge(track);
            }
        }
        finally
        {
            WeakReferenceMessenger.Default.Send(new Messages.TrackTwoStageUpdate(track, false));
        }
        
        // table rows and queue entries of the same file follow
        WeakReferenceMessenger.Default.Send(new Messages.QueueRequest(track, TableAction.UpdateItem));
        return true;
    }
    
    private static void Apply(Track track, TrackChanges changes)
    {
        var data = track.Data!;
        data.Title = changes.Title ?? data.Title;
        data.SubTitle = changes.Artist ?? data.SubTitle;
        data.Album = changes.Album ?? data.Album;
        data.AlbumArtist = changes.AlbumArtist ?? data.AlbumArtist;
        data.Publisher = changes.Publisher ?? data.Publisher;
        data.Composer = changes.Composer ?? data.Composer;
        data.Conductor = changes.Conductor ?? data.Conductor;
        data.Genre = changes.Genre ?? data.Genre;
        data.Comment = changes.Comment ?? data.Comment;
        data.Number = ChooseNumber(changes.Number, data.Number);
        data.NumberOfTotal = ChooseNumber(changes.NumberOfTotal, data.NumberOfTotal);
        data.Year = ChooseNumber(changes.Year, data.Year);
        
        if (changes.UnsyncedLyrics != null)
        {
            track.Lyrics!.Update(changes.UnsyncedLyrics, LyricsInfo.LyricsFormat.UNSYNCHRONIZED);
        }
        if (changes.SyncedLyrics != null)
        {
            track.Lyrics!.Update(changes.SyncedLyrics, LyricsInfo.LyricsFormat.LRC);
        }
    }
    
    /// <summary>
    /// A text that is not a number is not written (the file writer would erase the tag with it)
    /// </summary>
    private static string ChooseNumber(string? requested, string current)
    {
        if (requested == null)
        {
            return current;
        }
        else
        {
            return requested.Length == 0 || int.TryParse(requested, CultureInfo.CurrentCulture, out _)
                ? requested
                : current;
        }
    }
    
    private static bool IsAt(Track track, string location) => track.Data != null && string.Equals(track.Data.Location, location, SCM);
}
