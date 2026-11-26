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
using MusicWaffle.Desktop.Models.Files;
using MusicWaffle.Desktop.Models.Messages;
using MusicWaffle.Desktop.Models.Player;
using MusicWaffle.Desktop.Models.UI;
using MusicWaffle.Desktop.Services.App;
using MusicWaffle.Desktop.Services.Files;
using MusicWaffle.Desktop.Services.Library;

namespace MusicWaffle.Desktop.ViewModels.Main.Body;

internal partial class ContentTableViewModel : ViewModelBase
{
    public event Action? ColumnsChanged;
    public event Action<IMediaItem>? SelectionRequested;
    public event Action? ActiveItemChanged;
    public bool TargetIsOnlineRadio => Target == NavigationTarget.OnlineRadio;
    public bool ConfirmMoveOnDragDrop => SettingsService.Live.General.ConfirmMoveOnDragDrop;
    public string PlaylistsDirectory => SettingsService.Live.General.PlaylistsDirectory;
    public NavigationTarget? Target { get; private set; } = null;
    public ColumnGroup? ColumnGroup { get; private set; } = null;
    
    /// <summary>
    /// The folder the table lists (the open folder of the "Computer" tree); null when it lists anything else
    /// </summary>
    public string? Folder { get; private set; } = null;
    
    /// <summary>
    /// The item the queue is on (playing or paused): its row is marked in the table. Null when the queue has none
    /// </summary>
    public IMediaItem? ActiveItem { get; private set; } = null;
    
    [ObservableProperty] private IReadOnlyList<IMediaItem> _rows = [];
    
    private static readonly StringComparison SCM = OperatingSystem.IsLinux() ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
    private SettingsService SettingsService { get; init; }
    
    public ContentTableViewModel(SettingsService settingsService)
    {
        SettingsService = settingsService;
    }
    
    public void RequestRebuild(IReadOnlyList<IMediaItem> ordered, IMediaItem start)
    {
        WeakReferenceMessenger.Default.Send(new Messages.QueueRebuildRequest(ordered, start));
    }
    
    public void RequestTableToQueueAction(IMediaItem value, TableAction action)
    {
        WeakReferenceMessenger.Default.Send(new Messages.QueueRequest(value, action));
    }
    
    public void RequestTableToQueueBatch(IReadOnlyList<IMediaItem> items, IMediaItem target, TableAction action)
    {
        WeakReferenceMessenger.Default.Send(new Messages.QueueBatchRequest(items, target, action));
    }
    
    /// <param name="folder">The folder the rows are the files of (only for the content of a folder)</param>
    public void SetContent(NavigationTarget target, ColumnGroup? group, IReadOnlyList<IMediaItem> rows, string? folder = null)
    {
        var updateRequired = Target != target;
        
        ColumnGroup = group;
        Target = target;
        Folder = folder;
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
    
    public void SetActiveItem(IMediaItem? item)
    {
        ActiveItem = item;
        ActiveItemChanged?.Invoke();
    }
    
    public bool IsActive(IMediaItem row)
    {
        // rows are re-read on every navigation: match by location, not by instance
        return ActiveItem != null && string.Equals(row.Location, ActiveItem.Location, SCM);
    }
    
    public void DeleteFiles(IReadOnlyList<Track> tracks, bool permanent)
    {
        var deleted = new HashSet<IMediaItem>(ReferenceEqualityComparer.Instance);
        foreach (var track in tracks)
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
                    deleted.Add(track);
                }
                catch (Exception ex)
                {
                    Log.Write(LogType.ERROR, $"[ContentTableViewModel] Failed to delete '{location}', ex: '{ex.Message}'");
                }
            }
        }
        
        // the table is rebuilt once, not once per file
        if (deleted.Count > 0)
        {
            Rows = Rows.Where(x => !deleted.Contains(x)).ToList();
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

    public void DeletePlaylists(IReadOnlyList<Playlist> playlists, bool permanent)
    {
        //TODO: low: unify delete track, delete playlist && make it flexible (expandable)
        var deleted = new HashSet<IMediaItem>(ReferenceEqualityComparer.Instance);
        foreach (var playlist in playlists)
        {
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
                deleted.Add(playlist);
            }
            catch (Exception ex)
            {
                Log.Write(LogType.ERROR, $"[ContentTableViewModel] Failed to delete '{playlist.Location}', ex: '{ex.Message}'");
            }
        }
        
        // the table is rebuilt once, not once per file
        if (deleted.Count > 0)
        {
            Rows = Rows.Where(x => !deleted.Contains(x)).ToList();
        }
    }
    
    /// <summary>
    /// Appends the tracks among the queue items to the end of the playlist (in the given order, duplicates included)
    /// </summary>
    public void AppendToPlaylist(Playlist playlist, IEnumerable<QueueItem> items)
    {
        var added = items
            .Where(x => x.Item is Track)
            .Select(x => new PlaylistEntry(x.Item.Location, x.Item.Title, x.Item.SubTitle, x.Item.Duration))
            .ToList();
        if (added.Count > 0)
        {
            try
            {
                PlaylistManagerService.Write(playlist.Location, playlist.Title, playlist.Entries.Concat(added));
                
                // the file is written: the object follows it (a second drop before the table reloads must not lose these)
                playlist.Entries.AddRange(added);
                
                // the table reloads, so the count and the duration follow
                WeakReferenceMessenger.Default.Send(new Messages.FolderContentChanged(Path.GetDirectoryName(playlist.Location) ?? string.Empty));
            }
            catch (Exception ex)
            {
                // silent for the user: logged only
                Log.Write(LogType.ERROR, $"[ContentTableViewModel] Failed to append to '{playlist.Location}', ex: '{ex.Message}'");
            }
        }
    }
    
    /// <summary>
    /// Where files dropped from outside onto the table go and what they have to be: the open folder takes tracks, the playlist
    /// table takes playlists. Null when the table takes no drop
    /// </summary>
    public (string Directory, DroppedFileKind Kind)? GetDropFolder()
    {
        return Target switch
        {
            NavigationTarget.LocalComputer when Folder != null => (Folder, DroppedFileKind.Tracks),
            NavigationTarget.PlaylistExplorer => (PlaylistsDirectory, DroppedFileKind.Playlists),
            _ => null
        };
    }
    
    /// <summary>
    /// Moves the files dropped from outside into the folder (library, queue and playlists follow the tracks)
    /// </summary>
    /// <param name="resolve">Answers what to do with a file name that is taken in the folder (and whether it is so for the rest)</param>
    public Task<int> MoveFilesAsync(DroppedFiles files, string directory, Func<string, Task<(FileCollision Choice, bool ApplyToAll)>> resolve)
    {
        return DroppedFilesMoveService.MoveAsync(files, directory, PlaylistsDirectory, resolve);
    }
}