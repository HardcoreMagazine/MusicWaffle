using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Messaging;
using MusicWaffle.Core.Audio.Models.Playback;
using MusicWaffle.Core.Database.Models;
using MusicWaffle.Core.Diagnostics;
using MusicWaffle.Desktop.Models.Files;
using MusicWaffle.Desktop.Models.Messages;
using MusicWaffle.Desktop.Models.Player;
using MusicWaffle.Desktop.Models.Settings;
using MusicWaffle.Desktop.Models.UI;
using MusicWaffle.Desktop.Services.App;
using MusicWaffle.Desktop.Services.Files;
using MusicWaffle.Desktop.Services.Library;

namespace MusicWaffle.Desktop.ViewModels.Main.Body;

internal partial class ContentTableViewModel : ViewModelBase, IRecipient<Messages.TableRowDensityChanged>
{
    public event Action? ColumnsChanged;
    public event Action<IMediaItem>? SelectionRequested;
    public event Action? ActiveItemChanged;
    
    /// <summary>
    /// Rows went out of reach or came back (a drive was disconnected or connected)
    /// </summary>
    public event Action? AvailabilityChanged;
    public bool TargetIsOnlineRadio => Target == NavigationTarget.OnlineRadio;
    public bool ConfirmMoveOnDragDrop => SettingsService.Live.General.ConfirmMoveOnDragDrop;
    public bool IsDenseRows => SettingsService.Live.General.TableRowDensity == TableRowDensity.Dense;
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
    
    /// <summary>
    /// The rows as the table shows them now (sorted); set by the table
    /// </summary>
    public Func<IReadOnlyList<IMediaItem>>? ScreenOrder { get; set; }
    
    [ObservableProperty] private IReadOnlyList<IMediaItem> _rows = [];
    
    // rows that came back are announced to the table in batches: they un-dim while the rest are still being read
    private const int RestoreBatch = 25;
    private static readonly StringComparison SCM = OperatingSystem.IsLinux() ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
    
    // one check at a time: a drive that comes and goes quickly must not leave the rows in the state of an older check
    private readonly SemaphoreSlim _availabilityGate = new SemaphoreSlim(1, 1);
    
    // playlists (their files) that are out of reach: read and changed on the UI thread only
    private readonly HashSet<string> _unreachablePlaylists = [];
    private SettingsService SettingsService { get; init; }
    
    // the stations as the table showed them when it was left: "next" and "previous" of a station follow them
    private IReadOnlyList<RadioStation>? _lastStationOrder = null;
    
    public ContentTableViewModel(SettingsService settingsService)
    {
        SettingsService = settingsService;
        
        DriveMonitorService.Changed += OnDrivesChanged;
        WeakReferenceMessenger.Default.RegisterAll(this);
    }
    
    public void Receive(Messages.TableRowDensityChanged message)
    {
        OnPropertyChanged(nameof(IsDenseRows));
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
        RememberStationOrder();
        
        var updateRequired = Target != target;
        
        ColumnGroup = group;
        Target = target;
        Folder = folder;
        Rows = rows;
        
        // the playlists are looked at after the table is shown
        _unreachablePlaylists.Clear();
        _ = CheckPlaylistsAsync(rows);
        
        if (updateRequired)
        {
            OnPropertyChanged(nameof(TargetIsOnlineRadio));
            ColumnsChanged?.Invoke();
        }
    }
    
    /// <summary>
    /// Shows nothing: the table is as it was before anything was opened
    /// </summary>
    public void Clear()
    {
        RememberStationOrder();
        
        var updateRequired = Target != null;
        
        ColumnGroup = null;
        Target = null;
        Folder = null;
        Rows = [];
        _unreachablePlaylists.Clear();
        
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
    
    /// <summary>
    /// The stations in the order of the table: as it shows them (sorted) while it lists the stations,
    /// else as it showed them when it was left. Stations deleted since are dropped, new ones come last.
    /// When the table never showed them: the order of the library
    /// </summary>
    public IReadOnlyList<RadioStation> GetStationOrder()
    {
        IReadOnlyList<RadioStation> order;
        
        if (Target == NavigationTarget.OnlineRadio && ScreenOrder != null)
        {
            order = ScreenOrder().OfType<RadioStation>().ToList();
        }
        else
        {
            var library = RadioStationManagerService.GetAll();
            if (_lastStationOrder == null)
            {
                order = library;
            }
            else
            {
                var current = library.ToDictionary(x => x.ID);
                var ordered = new List<RadioStation>();
                foreach (var seen in _lastStationOrder)
                {
                    if (current.Remove(seen.ID, out var fresh))
                    {
                        ordered.Add(fresh);
                    }
                }
                ordered.AddRange(library.Where(x => current.ContainsKey(x.ID)));
                order = ordered;
            }
        }
        
        return order;
    }
    
    /// <summary>
    /// The file of the row (the files of the entries, for a playlist) is out of reach, its drive may be disconnected: the row is shown dimmed
    /// </summary>
    public bool IsUnreachable(IMediaItem item)
    {
        return item switch
        {
            Track { Inaccessible: true } => true,
            Playlist playlist => _unreachablePlaylists.Contains(playlist.Location),
            _ => false
        };
    }
    
    /// <summary>
    /// Looks at the disk again for a playlist that was out of reach (its drive may be back). Returns false while it is
    /// </summary>
    public bool TryRestore(Playlist playlist)
    {
        if (_unreachablePlaylists.Contains(playlist.Location) 
            && !PlaylistManagerService.IsOutOfReach(PlaylistManagerService.GetEntryLocations(playlist)))
        {
            _unreachablePlaylists.Remove(playlist.Location);
        }
        return !_unreachablePlaylists.Contains(playlist.Location);
    }
    
    /// <summary>
    /// Deletes the files, the tracks leave the library and the table. With "permanent" off the files go to the trash.
    /// The files are handled off the UI thread (a big file on a slow drive takes a while)
    /// </summary>
    /// <returns>The tracks the trash could not take: they stay as they were (the file, the library entry, the row)</returns>
    public async Task<IReadOnlyList<Track>> DeleteFilesAsync(IReadOnlyList<Track> tracks, bool permanent)
    {
        var targets = new List<ItemLocation<Track>>();
        foreach (var track in tracks)
        {
            if (track.Data != null)
            {
                targets.Add(new ItemLocation<Track>(track, track.Data.Location));
                
                // the file has to be released first: ItemDeleted stops playback, clears the active item and removes the track from the queue
                WeakReferenceMessenger.Default.Send(new Messages.ItemDeleted(track));
            }
        }
        
        var locations = targets.Select(x => x.Location).ToList();
        var deletion = await Task.Run(() => DeleteLocations(locations, permanent));
        var gone = deletion.Gone;
        var notTrashed = deletion.NotTrashed;
        
        var deleted = new HashSet<IMediaItem>(ReferenceEqualityComparer.Instance);
        var kept = new List<Track>();
        foreach (var target in targets)
        {
            var track = target.Item;
            var location = target.Location;
            if (gone.Contains(location))
            {
                try
                {
                    TrackManagerService.Delete(location);
                    deleted.Add(track);
                }
                catch (Exception ex)
                {
                    Log.Write(LogType.ERROR, $"[ContentTableViewModel] Failed to remove '{location}' from the library, ex: '{ex.Message}'");
                }
            }
            else
            {
                if (notTrashed.Contains(location))
                {
                    kept.Add(track);
                }
            }
        }
        
        // the table is rebuilt once, not once per file
        if (deleted.Count > 0)
        {
            Rows = Rows.Where(x => !deleted.Contains(x)).ToList();
        }
        
        return kept;
    }
    
    /// <summary>
    /// The row of a track whose file is out of reach leaves the library, the table and the queue (the file is not touched)
    /// </summary>
    public void RemoveFromLibrary(Track track)
    {
        if (track.Data != null)
        {
            // the queue lets go of the track: when it was the active one, playback stops and nothing stays marked
            WeakReferenceMessenger.Default.Send(new Messages.ItemDeleted(track));
            TrackManagerService.Delete(track.Data.Location);
            Rows = Rows.Where(x => !ReferenceEquals(x, track)).ToList();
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

    /// <returns>The playlists the trash could not take: they stay as they were (the file and the row)</returns>
    public async Task<IReadOnlyList<Playlist>> DeletePlaylistsAsync(IReadOnlyList<Playlist> playlists, bool permanent)
    {
        var locations = playlists.Select(x => x.Location).ToList();
        var deletion = await Task.Run(() => DeleteLocations(locations, permanent));
        var gone = deletion.Gone;
        var notTrashed = deletion.NotTrashed;
        
        var deleted = new HashSet<IMediaItem>(ReferenceEqualityComparer.Instance);
        var kept = new List<Playlist>();
        foreach (var playlist in playlists)
        {
            if (gone.Contains(playlist.Location))
            {
                deleted.Add(playlist);
            }
            else
            {
                if (notTrashed.Contains(playlist.Location))
                {
                    kept.Add(playlist);
                }
            }
        }
        
        // the table is rebuilt once, not once per file
        if (deleted.Count > 0)
        {
            Rows = Rows.Where(x => !deleted.Contains(x)).ToList();
        }
        
        return kept;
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
    public DropFolder? GetDropFolder()
    {
        return Target switch
        {
            NavigationTarget.LocalComputer when Folder != null => new DropFolder(Folder, DroppedFileKind.Tracks),
            NavigationTarget.PlaylistExplorer => new DropFolder(PlaylistsDirectory, DroppedFileKind.Playlists),
            _ => null
        };
    }
    
    /// <summary>
    /// Moves the files dropped from outside into the folder (library, queue and playlists follow the tracks)
    /// </summary>
    /// <param name="resolve">Answers what to do with a file name that is taken in the folder (and whether it is so for the rest)</param>
    public Task<int> MoveFilesAsync(DroppedFiles files, string directory, Func<string, Task<CollisionAnswer>> resolve)
    {
        return DroppedFilesMoveService.MoveAsync(files, directory, PlaylistsDirectory, resolve);
    }
    
    /// <summary>
    /// Called before the table is changed: the stations it lists are noted in the order they are seen in
    /// </summary>
    private void RememberStationOrder()
    {
        if (Target == NavigationTarget.OnlineRadio && ScreenOrder != null)
        {
            _lastStationOrder = ScreenOrder().OfType<RadioStation>().ToList();
        }
    }
    
    private void OnDrivesChanged(IReadOnlyList<string> mounts)
    {
        // the monitor runs on its own thread: the rows are touched on the UI one
        Dispatcher.UIThread.Post(() => _ = RefreshAvailabilityAsync(mounts));
    }
    
    private async Task RefreshAvailabilityAsync(IReadOnlyList<string> mounts)
    {
        await _availabilityGate.WaitAsync();
        try
        {
            // the tracks that live on the drives that came or went
            var affected = new List<ItemLocation<Track>>();
            foreach (var track in Rows.OfType<Track>())
            {
                if (track.Data != null && DriveMonitorService.IsOn(track.Data.Location, mounts))
                {
                    affected.Add(new ItemLocation<Track>(track, track.Data.Location));
                }
            }
            
            if (affected.Count > 0)
            {
                // the disk is asked off the UI thread: a drive on its way out can answer slowly
                var present = await Task.Run(() =>
                {
                    return affected
                        .Where(x => DriveMonitorService.IsReachable(x.Location)).Select(x => x.Item)
                        .ToHashSet();
                });
                
                // the ones that went out are marked first: it is instant, reading the ones that came back is not
                foreach (var item in affected.Where(x => !present.Contains(x.Item)))
                {
                    item.Item.Inaccessible = true;
                }
                AvailabilityChanged?.Invoke();
                
                var restored = 0;
                foreach (var track in present.Where(x => x.Inaccessible))
                {
                    await track.RestoreAsync();
                    restored++;
                    if (restored % RestoreBatch == 0)
                    {
                        AvailabilityChanged?.Invoke();
                    }
                }
                AvailabilityChanged?.Invoke();
            }
            
            await RefreshPlaylistsAsync(mounts);
        }
        catch (Exception ex)
        {
            Log.Write(LogType.ERROR, $"[ContentTableViewModel] Failed to refresh the availability of the rows: '{ex.Message}'");
        }
        finally
        {
            _availabilityGate.Release();
        }
    }
    
    private async Task RefreshPlaylistsAsync(IReadOnlyList<string> mounts)
    {
        // the playlists that hold a file on the drives that came or went
        var affected = Rows.OfType<Playlist>()
            .Where(x => x.Entries.Any(entry => DriveMonitorService.IsOn(entry.Location, mounts)))
            .Select(x => new PlaylistFiles(x.Location, PlaylistManagerService.GetEntryLocations(x)))
            .ToList();
        
        if (affected.Count > 0)
        {
            var gone = await Task.Run(() => affected
                .Where(x => PlaylistManagerService.IsOutOfReach(x.Files))
                .Select(x => x.Location)
                .ToList());
            
            _unreachablePlaylists.ExceptWith(affected.Select(x => x.Location));
            _unreachablePlaylists.UnionWith(gone);
            AvailabilityChanged?.Invoke();
        }
    }
    
    private async Task CheckPlaylistsAsync(IReadOnlyList<IMediaItem> rows)
    {
        try
        {
            // the entries are copied here: the lists belong to the UI thread, the files are looked at off it
            var playlists = rows.OfType<Playlist>()
                .Select(x => new PlaylistFiles(x.Location, PlaylistManagerService.GetEntryLocations(x)))
                .ToList();
            
            if (playlists.Count > 0)
            {
                var gone = await Task.Run(() => playlists
                    .Where(x => PlaylistManagerService.IsOutOfReach(x.Files))
                    .Select(x => x.Location)
                    .ToList());
                
                // another table may be shown by now
                if (ReferenceEquals(Rows, rows))
                {
                    _unreachablePlaylists.Clear();
                    _unreachablePlaylists.UnionWith(gone);
                    AvailabilityChanged?.Invoke();
                }
            }
        }
        catch (Exception ex)
        {
            Log.Write(LogType.ERROR, $"[ContentTableViewModel] Failed to check the files of the playlists: '{ex.Message}'");
        }
    }
    
    /// <summary>
    /// Deletes the files one after another (runs off the UI thread)
    /// </summary>
    /// <returns>The files that are gone and the files the trash could not take. A file that failed is in neither (it is in the log)</returns>
    private static DeleteResult DeleteLocations(IEnumerable<string> locations, bool permanent)
    {
        var gone = new HashSet<string>();
        var notTrashed = new HashSet<string>();
        
        foreach (var location in locations)
        {
            try
            {
                var isGone = true;
                if (File.Exists(location))
                {
                    if (permanent)
                    {
                        File.Delete(location);
                    }
                    else
                    {
                        isGone = FileToTrashService.TryMove(location);
                    }
                }
                
                if (isGone)
                {
                    gone.Add(location);
                }
                else
                {
                    notTrashed.Add(location);
                }
            }
            catch (Exception ex)
            {
                Log.Write(LogType.ERROR, $"[ContentTableViewModel] Failed to delete '{location}', ex: '{ex.Message}'");
            }
        }
        
        return new DeleteResult(gone, notTrashed);
    }
}