using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Messaging;
using MusicWaffle.Core.Audio.Models;
using MusicWaffle.Core.Database.Library;
using MusicWaffle.Core.Diagnostics;
using MusicWaffle.Desktop.Models.Messages;
using MusicWaffle.Desktop.Models.Player;
using MusicWaffle.Desktop.Models.UI;
using MusicWaffle.Desktop.Services;
using MusicWaffle.Desktop.Services.Files;
using MusicWaffle.Desktop.Services.Library;

namespace MusicWaffle.Desktop.ViewModels.Main.Body;

internal partial class ContentTableViewModel : ViewModelBase
{
    public event Action? ColumnsChanged;
    public event Action<IMediaItem>? SelectionRequested;
    public NavigationTarget? Target { get; private set; } = null;
    public ColumnGroup? ColumnGroup { get; private set; } = null;
    public bool TargetIsOnlineRadio => Target == NavigationTarget.OnlineRadio;
    
    [ObservableProperty] private IReadOnlyList<IMediaItem> _rows = [];
    private static readonly StringComparison SCM = OperatingSystem.IsLinux() ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
    
    public void RequestRebuild(IReadOnlyList<IMediaItem> ordered, IMediaItem start)
    {
        WeakReferenceMessenger.Default.Send(new Messages.QueueRebuildRequest(ordered, start));
    }
    
    public void RequestTableToQueueAction(IMediaItem value, TableAction action)
    {
        WeakReferenceMessenger.Default.Send(new Messages.QueueRequest(value, action));
    }
    
    public void SetContent(NavigationTarget target, ColumnGroup? group, IReadOnlyList<IMediaItem> rows)
    {
        var updateRequired = Target != target;
        
        ColumnGroup = group;
        Target = target;
        Rows = rows;
        
        if (updateRequired)
        {
            OnPropertyChanged(nameof(TargetIsOnlineRadio));
            ColumnsChanged?.Invoke();
        }
    }
    
    public void Select(IMediaItem item)
    {
        // rows are re-read on every navigation: match by location, not by instance
        var row = Rows.FirstOrDefault(x => string.Equals(x.Location, item.Location, SCM));
        if (row != null)
        {
            SelectionRequested?.Invoke(row);
        }
    }
    
    public void DeleteFile(Track track, bool permanent)
    {
        if (track.Data != null)
        {
            var location = track.Data.Location;
            
            // stop playback | clear active | remove from queue: the file has to be released first
            WeakReferenceMessenger.Default.Send(new Messages.ItemDeleted(track));
            try
            {
                if (File.Exists(location))
                {
                    if (permanent)
                    {
                        File.Delete(location);
                    }
                    else
                    {
                        FileToTrashService.Move(location);
                    }
                }
                TrackManagerService.Delete(location);
                Rows = Rows.Where(x => !ReferenceEquals(x, track)).ToList();
            }
            catch (Exception ex)
            {
                Log.Write(LogType.ERROR, $"[ContentTableViewModel] Failed to delete '{location}', ex: '{ex.Message}'");
            }
        }
    }
    
    public async Task PlayPlaylistAsync(Playlist playlist)
    {
        try
        {
            // missing and unsupported files are skipped (they stay in the playlist file)
            var files = playlist.Entries
                .Select(x => new FileInfo(x.Location))
                .Where(x => x.Exists && Core.Audio.SupportedFormats.Audio.Contains(x.Extension.ToLowerInvariant()))
                .ToArray();
        
            // reads every file: off the UI thread
            var tracks = await Task.Run(() => TrackManagerService.GetByLocations(files));
            if (tracks.Count > 0)
            {
                WeakReferenceMessenger.Default.Send(new Messages.QueueRebuildRequest(tracks, tracks[0]));
            }
        }
        catch (Exception ex)
        {
            Log.Write(LogType.ERROR, $"[ContentTableViewModel] Failed to play '{playlist.Location}', ex: '{ex.Message}'");
        }
    }

    public void DeletePlaylist(Playlist playlist, bool permanent)
    {
        //TODO: low: unify delete track, delete playlist && make it flexible (expandable)
        try
        {
            if (File.Exists(playlist.Location))
            {
                if (permanent)
                {
                    File.Delete(playlist.Location);
                }
                else
                {
                    FileToTrashService.Move(playlist.Location);
                }
            }
            Rows = Rows.Where(x => !ReferenceEquals(x, playlist)).ToList();
        }
        catch (Exception ex)
        {
            Log.Write(LogType.ERROR, $"[ContentTableViewModel] Failed to delete '{playlist.Location}', ex: '{ex.Message}'");
        }
    }
}