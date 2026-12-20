using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using MusicWaffle.Core.Audio.Models.Playback;
using MusicWaffle.Core.Database.Models;
using MusicWaffle.Core.Diagnostics;
using MusicWaffle.Desktop.Models.Files;
using MusicWaffle.Desktop.Models.Messages;
using MusicWaffle.Desktop.Models.Player;
using MusicWaffle.Desktop.Models.Player.Lyrics;
using MusicWaffle.Desktop.Models.Settings;
using MusicWaffle.Desktop.Models.UI;
using MusicWaffle.Desktop.Services.App;
using MusicWaffle.Desktop.Services.Files;
using MusicWaffle.Desktop.Services.Formatting;
using MusicWaffle.Desktop.Services.Library;
using PlayerService = MusicWaffle.Desktop.Services.Playback.PlayerService;

namespace MusicWaffle.Desktop.ViewModels.Main.Body;

internal partial class QueueViewModel : ViewModelBase,
    IRecipient<Messages.QueueRequest>,
    IRecipient<Messages.QueueBatchRequest>,
    IRecipient<Messages.QueueRebuildRequest>,
    IRecipient<Messages.ItemEnded>,
    IRecipient<Messages.ItemDeleted>,
    IRecipient<Messages.TrackMoved>
{
    public event Action<SyncLyricLine>? ActiveLyricChanged;
    public ObservableCollection<QueueItem> Items { get; } = [];
    public int ActiveIndex => Active != null ? Items.IndexOf(Active) : -1;
    public bool ActiveItemIsSeekable => ActiveItemDuration > 0d || ActiveItemIsStation; // a station: inside what is held in memory
    public double TailDuration
    {
        get
        {
            double total = 0;
            if (ActiveIndex >= 0)
            {
                for (var i = ActiveIndex; i < Items.Count; i++)
                {
                    total += Items[i].Item.Duration;
                }
            }
            return total;
        }
    }
    public double ActiveItemDuration => Active?.Item.Duration ?? 0d;
    public string ActiveItemFullName
    {
        get
        {
            if (Active != null)
            {
                // local item: show "artist - title" when both are present
                if (IsLocalTrack(Active.Item))
                {
                    if (!string.IsNullOrWhiteSpace(Active.Item.SubTitle)
                        && !string.IsNullOrWhiteSpace(Active.Item.Title))
                    {
                        return $"{Active.Item.SubTitle} - {Active.Item.Title}";
                    }
                    else
                    {
                        // local item with the artist or the title missing: show the file name
                        return $"{(Active.Item as Track)!.Data?.Filename}";
                    }
                }
                else
                {
                    // non-local item: the live data from the stream when there is any,
                    // otherwise the stored title followed by the genre, book, podcast or series name when it has one
                    if (!string.IsNullOrWhiteSpace(_playerService.NowPlaying))
                    {
                        return _playerService.NowPlaying;
                    }
                    else
                    {
                        if (!string.IsNullOrWhiteSpace(Active.Item.SubTitle))
                        {
                            return $"{_playerService.StreamName ?? Active.Item.Title} [{Active.Item.SubTitle}]";
                        }
                        else
                        {
                            return $"{_playerService.StreamName ?? Active.Item.Title}";
                        }
                    }
                }
            }
            else
            {
                return string.Empty;
            }
        }
    }
    public string ActiveItemAlbum
    {
        get
        {
            if (Active != null)
            {
                if (IsLocalTrack(Active.Item))
                {
                    return $"{(Active.Item as Track)!.Data?.Album}";
                }
                else
                {
                    // live title is on the first line -> station name goes below it; else the stored location
                    return !string.IsNullOrWhiteSpace(_playerService.NowPlaying)
                        ? _playerService.StreamName ?? Active.Item.Title
                        : Active.Item.Location;
                }
            }
            else
            {
                return string.Empty;
            }
        }
    }
    public string ActiveItemDateCreated
    {
        get
        {
            if (Active != null && IsLocalTrack(Active.Item))
            {
                return $"{(Active.Item as Track)!.Data?.DateCreated}";
            }
            else
            {
                return string.Empty;
            }
        }
    }
    public string ActiveItemDetails
    {
        get
        {
            if (Active != null && IsLocalTrack(Active.Item))
            {
                var track = (Active.Item as Track)!;
                return $"{track.Data?.Codec} " +
                       $"{track.Data?.SampleRate} " +
                       $"{track.Data?.Bitrate} " +
                       $"{track.Data?.BitrateMode} " +
                       $"{track.Data?.ChannelMode} " +
                       $"{TimeConverterService.DoubleToTimeString(track.Data?.Duration ?? 0d)}";
            }
            else
            {
                // a station: its bitrate is measured while it plays, so there is none in the first seconds
                return ActiveItemIsStation && _playerService.StreamBitRate > 0
                    ? $"~{_playerService.StreamBitRate} kbps"
                    : string.Empty;
            }
        }
    }
    public byte[]? ActiveItemCoverArt
    {
        get
        {
            if (Active != null && IsLocalTrack(Active.Item))
            {
                return (Active.Item as Track)!.CoverArt;
            }
            else
            {
                return null;
            }
        }
    }
    public bool ActiveItemIsTrack => Active != null && IsLocalTrack(Active.Item);
    public bool ActiveItemIsStation => Active?.Item is RadioStation;
    public TrackLyrics? ActiveItemLyrics => (Active?.Item as Track)?.Lyrics;
    public AppSettings.GUISettings GUISettings => _settingsService.Live.GUI;
    public string PlaylistsDirectory => _settingsService.Live.General.PlaylistsDirectory;
    
    /// <summary>
    /// The stations in the order of the table (set by the owner of the table): "next" and "previous" go along it from a station
    /// </summary>
    public Func<IReadOnlyList<RadioStation>>? StationOrder { get; set; }
    
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(QueueStopAfterItemCommand))]
    [NotifyPropertyChangedFor(nameof(ActiveIndex))]
    [NotifyPropertyChangedFor(nameof(ActiveItemFullName))]
    [NotifyPropertyChangedFor(nameof(ActiveItemAlbum))]
    [NotifyPropertyChangedFor(nameof(ActiveItemDateCreated))]
    [NotifyPropertyChangedFor(nameof(ActiveItemDetails))]
    [NotifyPropertyChangedFor(nameof(ActiveItemCoverArt))]
    [NotifyPropertyChangedFor(nameof(ActiveItemDuration))]
    [NotifyPropertyChangedFor(nameof(ActiveItemIsTrack))]
    [NotifyPropertyChangedFor(nameof(ActiveItemLyrics))]
    [NotifyPropertyChangedFor(nameof(ActiveItemIsSeekable))]
    private QueueItem? _active;
    
    [ObservableProperty]
    private Repeat _repeatMode;
    
    [ObservableProperty]
    private bool _shuffleEnabled;
    
    [ObservableProperty]
    private bool _lyricEditMode;
    
    [ObservableProperty]
    private string _editableLyricsText = string.Empty;
    
    private static readonly StringComparison SCM = OperatingSystem.IsLinux() ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
    private readonly List<QueueItem> _unshuffledItems = [];
    private readonly PlayerService _playerService;
    private readonly SettingsService _settingsService;
    private ActiveSession? _restoringSession; // saved session whose queue is/may be loading
    private SyncLyricLine? _activeLyric;
    
    public QueueViewModel(PlayerService playerService, SettingsService settingsService)
    {
        _settingsService = settingsService;
        _playerService = playerService;
        
        RepeatMode = Repeat.Off;
        ShuffleEnabled = false;
        
        Items.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(ActiveIndex));
            OnPropertyChanged(nameof(TailDuration));
        };
        
        _playerService.PropertyChanged += (_, e) =>
        {
            switch (e.PropertyName)
            {
                case nameof(PlayerService.Position):
                    UpdateActiveLyric(_playerService.Position);
                    break;
                case nameof(PlayerService.NowPlaying) or nameof(PlayerService.StreamName):
                    OnPropertyChanged(nameof(ActiveItemFullName));
                    OnPropertyChanged(nameof(ActiveItemAlbum));
                    break;
                case nameof(PlayerService.StreamBitRate):
                    OnPropertyChanged(nameof(ActiveItemDetails));
                    break;
            }
        };
        
        _playerService.PlaybackLost += OnPlaybackLost;
        DriveMonitorService.Changed += OnDrivesChanged;
        WeakReferenceMessenger.Default.RegisterAll(this);
    }
    
    partial void OnActiveChanged(QueueItem? oldValue, QueueItem? newValue)
    {
        oldValue?.IsActive = false;
        newValue?.IsActive = true;
        
        // lyric state belongs to the previous item
        _activeLyric?.IsActive = false;
        _activeLyric = null;
        LyricEditMode = false;
    }
    
    partial void OnShuffleEnabledChanged(bool value)
    {
        // nothing to shuffle when there is no active item or the queue has 2 items or fewer
        if (Items.Count > 2 && Active != null)
        {
            List<QueueItem> reorderedItems;
            if (value)
            {
                _unshuffledItems.Clear();
                _unshuffledItems.AddRange(Items);
                reorderedItems = [Active, .. Items.Where(q => !q.IsActive).Shuffle()];
            }
            else
            {
                var current = Items.ToHashSet();
                var known = _unshuffledItems.Where(current.Contains).ToList();
                var knownSet = known.ToHashSet();
                // the known order is restored; items added since are appended at the end
                reorderedItems = [.. known, .. Items.Where(q => !knownSet.Contains(q))];
            }
            
            Items.Clear();
            foreach (var item in reorderedItems)
            {
                Items.Add(item);
            }
        }
    }

    partial void OnLyricEditModeChanged(bool value)
    {
        if (value)
        {
            var lyrics = ActiveItemLyrics;
            if (lyrics != null)
            {
                var sync = lyrics.GetRawText(true);
                EditableLyricsText = !string.IsNullOrEmpty(sync) 
                    ? sync 
                    : lyrics.GetRawText(false);
            }
        }
        else
        {
            EditableLyricsText = string.Empty;
        }
    }
    
    public void Receive(Messages.QueueRequest message)
    {
        switch (message.Action)
        {
            case TableAction.UpdateItem:
                MediaUpdated(message.Item);
                break;
            case TableAction.PlayNow when IsPlayable(message.Item):
                MediaPlayNow(message.Item);
                break;
            case TableAction.AddNext when IsPlayable(message.Item):
                MediaAddNext(message.Item);
                break;
            case TableAction.AddLast when IsPlayable(message.Item):
                AddMediaLast(message.Item);
                break;
            default:
                break;
        }
    }
    
    public void Receive(Messages.QueueBatchRequest message)
    {
        // only local tracks go into the queue as a block, and only the ones that can still be played
        var items = message.Items.Where(x => IsLocalTrack(x) && IsPlayable(x)).ToList();
        if (items.Count > 0)
        {
            switch (message.Action)
            {
                case TableAction.PlayNow:
                    // the row the menu was opened on plays (the first one when it can not be played any more)
                    MediaPlayNowMany(items, Math.Max(0, items.FindIndex(x => ReferenceEquals(x, message.Target))));
                    break;
                case TableAction.AddNext:
                    MediaAddNextMany(items);
                    break;
                case TableAction.AddLast:
                    AddMediaLastMany(items);
                    break;
                default:
                    break;
            }
        }
    }
    
    public void Receive(Messages.QueueRebuildRequest message)
    {
        RebuildQueue(message.Items, message.Start);
    }

    public void Receive(Messages.ItemEnded message)
    {
        if (message.Item.Duration > 0 && message.Item is Track t && IsPlayable(t))
        {
            // sent only when the player reports the item as ended: the position reached the duration, or the engine went idle
            TrackManagerService.IncrementPlayCount(t);
            WeakReferenceMessenger.Default.Send(new Messages.QueueRequest(t, TableAction.UpdateItem));
        }
        // only the active item can end; anything else is a stale message
        if (Active != null && ReferenceEquals(Active.Item, message.Item))
        {
            AdvanceQueue();
        }
    }
    
    public void Receive(Messages.ItemDeleted message)
    {
        RemoveFromQueue(Items.Where(x => IsSameItem(x.Item, message.Item)).ToList());
    }
    
    public void Receive(Messages.TrackMoved message)
    {
        // the entries still hold the old place: they follow the track to the new one
        MediaUpdated(message.Track, message.OldLocation);
    }
    
    public List<PlaylistEntry> GetPlaylistEntries()
    {
        return GetPlaylistEntries(Items);
    }
    
    /// <summary>
    /// Playlist entries of the tracks among the given queue items, in the given order
    /// </summary>
    public List<PlaylistEntry> GetPlaylistEntries(IEnumerable<QueueItem> source)
    {
        return source
            .Where(x => x.Item is Track)
            .Select(x => new PlaylistEntry(x.Item.Location, x.Item.Title, x.Item.SubTitle, x.Item.Duration))
            .ToList();
    }
    
    /// <summary>
    /// Puts the tracks into the queue in front of the item at "index" (at the end when it is past the last one), in the given order.
    /// A queue that holds something else than tracks (radio) is replaced, and the first track plays
    /// </summary>
    public void InsertItems(IReadOnlyList<IMediaItem> items, int index)
    {
        var tracks = items.Where(x => IsLocalTrack(x) && IsPlayable(x)).ToList();
        if (tracks.Count > 0)
        {
            if (CanQueue(tracks[0]))
            {
                var at = Math.Clamp(index, 0, Items.Count);
                foreach (var track in tracks)
                {
                    Items.Insert(at++, new QueueItem(track));
                }
            }
            else
            {
                MediaPlayNowMany(tracks, 0);
            }
        }
    }
    
    /// <summary>
    /// Moves the items as one block (in the order of the queue) in front of the item at "index" (to the end when it is past the last one).
    /// While shuffle is on, the block takes the same place in the list that restores the order
    /// </summary>
    public void MoveItems(IReadOnlyList<QueueItem> items, int index)
    {
        var moving = items.Where(Items.Contains).Distinct().OrderBy(Items.IndexOf).ToList();
        if (moving.Count > 0)
        {
            var set = moving.ToHashSet();
            // the first item at or after the drop place that does not move: the block goes in front of it
            var anchor = Items.Skip(Math.Clamp(index, 0, Items.Count)).FirstOrDefault(x => !set.Contains(x));
            var first = Items.IndexOf(moving[0]);
            var last = Items.IndexOf(moving[^1]);
            var end = anchor != null ? Items.IndexOf(anchor) : Items.Count;
            // a block that is one run right in front of the anchor is there already
            if (last - first != moving.Count - 1 || last + 1 != end)
            {
                foreach (var item in moving)
                {
                    var from = Items.IndexOf(item);
                    var to = anchor != null ? Items.IndexOf(anchor) : Items.Count;
                    if (from < to)
                    {
                        to--;
                    }
                    if (from != to)
                    {
                        Items.Move(from, to);
                    }
                }
                
                if (ShuffleEnabled)
                {
                    var known = moving.Where(_unshuffledItems.Contains).ToList();
                    if (known.Count > 0)
                    {
                        _unshuffledItems.RemoveAll(known.Contains);
                        var at = anchor != null ? _unshuffledItems.IndexOf(anchor) : -1;
                        _unshuffledItems.InsertRange(at >= 0 ? at : _unshuffledItems.Count, known);
                    }
                }
            }
        }
    }
    
    #region ActiveSession
    
    public void ExportPartial(ActiveSession session)
    {
        if (_restoringSession != null && Items.Count == 0 && Active == null)
        {
            // closed before the saved queue finished loading, and nothing new was queued: it is kept as it was
            session.Queue = _restoringSession.Queue;
            session.UnshuffledQueueIndexes = _restoringSession.UnshuffledQueueIndexes;
            session.ActiveItemIndex = _restoringSession.ActiveItemIndex;
            session.ActiveItemPosition = _restoringSession.ActiveItemPosition;
        }
        else
        {
            session.Queue = Items.Select(x => x.Item.Location).ToList();
            // unshuffled order is saved as positions in the queue (items that left the queue are skipped)
            session.UnshuffledQueueIndexes = ShuffleEnabled
                ? _unshuffledItems.Select(x => Items.IndexOf(x)).Where(i => i >= 0).ToList()
                : [];
            session.ActiveItemIndex = ActiveIndex;
            // a station is a live stream: there is no position to come back to
            session.ActiveItemPosition = ActiveItemIsTrack ? _playerService.Position : 0d;
        }
        session.ShuffleEnabled = ShuffleEnabled;
        session.RepeatMode = RepeatMode;
    }

    public async Task RestorePartialAsync(ActiveSession session)
    {
        _restoringSession = session;
        try
        {
            RepeatMode = session.RepeatMode;
            ShuffleEnabled = session.ShuffleEnabled;
            
            // reads every queued file: off the UI thread
            var loaded = await Task.Run(() => LoadSessionItems(session));
            
            // the user started a queue of their own in the meantime: theirs wins
            if (Items.Count == 0 && Active == null)
            {
                // one entry per saved position, null = the item could not be loaded (gone, not supported)
                var entries = session.Queue
                    .Select(location => loaded.TryGetValue(location, out var item) ? new QueueItem(item) : null)
                    .ToArray();
                
                foreach (var entry in entries.OfType<QueueItem>())
                {
                    Items.Add(entry);
                }
                
                // unshuffled order: saved positions -> entries
                _unshuffledItems.AddRange(session.UnshuffledQueueIndexes.Select(entries.ElementAtOrDefault).OfType<QueueItem>());
                
                // the entry that was active at the saved position (the active item can be anywhere in the queue)
                var active = entries.ElementAtOrDefault(session.ActiveItemIndex);
                if (active is { Item: not Track or Track { Inaccessible: false } })
                {
                    SetActive(active);
                    // a station is a live stream: it always starts at the live edge
                    if (IsLocalTrack(active.Item) && _settingsService.Live.Player.SaveActiveTrackPlaytime)
                    {
                        _playerService.Seek(session.ActiveItemPosition);
                    }
                }
                
                _restoringSession = null;
            }
        }
        catch (Exception ex)
        {
            Log.Write(LogType.ERROR, $"[QueueViewModel] Failed to restore the queue: '{ex.Message}'");
        }
    }

    private static Dictionary<string, IMediaItem> LoadSessionItems(ActiveSession session)
    {
        // every distinct location is loaded once, entries with the same location share the item
        var loaded = new Dictionary<string, IMediaItem>();
        
        // local files: one library call for all of them (rooted path = local file, anything else is online)
        var files = session.Queue.Distinct().Where(Path.IsPathRooted).Where(File.Exists).Select(x => new FileInfo(x)).ToArray();
        foreach (var track in TrackManagerService.GetByLocations(files))
        {
            if (track.Data != null)
            {
                loaded[track.Data.Location] = track;
            }
        }
        
        // online items: saved stations matched by URL (deleted or re-addressed since -> not loaded)
        foreach (var station in RadioStationManagerService.GetAll().Where(x => session.Queue.Contains(x.Location)))
        {
            loaded[station.Location] = station;
        }
        
        return loaded;
    }
    
    #endregion
    
    #region ExternalInteractions
    
    [RelayCommand]
    private void PreviousItem()
    {
        // a station goes along the table, the rules of the queue are for the tracks
        if (!TryStepStation(-1))
        {
            StepBackQueue();
        }
    }
    
    [RelayCommand]
    private void SeekToLyric(SyncLyricLine? line)
    {
        if (line != null)
        {
            _playerService.Seek(line.Timestamp.TotalSeconds);
        }
    }
    
    [RelayCommand]
    private async Task UpdateActiveItemLyrics()
    {
        if (ActiveItemIsTrack)
        {
            if (Active?.Item is Track track && !track.Inaccessible && track.Lyrics != null)
            {
                // kept for the failure path: this edit is made on the live object
                var synced = track.Lyrics.SyncedLyrics;
                var unsynced = track.Lyrics.UnsyncedLyrics;
    
                track.Lyrics.Update(EditableLyricsText);
                _activeLyric = null; // "Update" replaced the lines -> the old line is gone
    
                WeakReferenceMessenger.Default.Send(new Messages.TrackTwoStageUpdate(track, true));
                try
                {
                    await track.SaveChangesAsync();
                    TrackManagerService.Merge(track);
                }
                catch (Exception ex)
                {
                    // not written -> not shown
                    track.Lyrics.SyncedLyrics = synced;
                    track.Lyrics.UnsyncedLyrics = unsynced;
                    Log.Write(LogType.ERROR, $"[QueueViewModel] Failed to update lyrics for '{track.Data?.Location}': '{ex.Message}'");
                }
                finally
                {
                    WeakReferenceMessenger.Default.Send(new Messages.TrackTwoStageUpdate(track, false));
                }
    
                // table rows and other queue entries of the same file follow
                WeakReferenceMessenger.Default.Send(new Messages.QueueRequest(track, TableAction.UpdateItem));
                UpdateActiveLyric(_playerService.Position);
            }
        }
        LyricEditMode = false;
    }
    
    /// <summary>
    /// Cleans and builds queue from given collection & highlighted (targeted) item
    /// </summary>
    private void RebuildQueue(IEnumerable<IMediaItem> values, IMediaItem clickTarget)
    {
        if (IsPlayable(clickTarget)) // clickTarget must be playable (items that are not files always count as playable)
        {
            // not all object types can be queued
            if (!IsLocalTrack(clickTarget))
            {
                MediaPlayNow(clickTarget);
            }
            else
            {
                var startItem = new QueueItem(clickTarget);
                var items = values
                    .Where(x => IsLocalTrack(x) && IsPlayable(x))
                    .Select(x => ReferenceEquals(x, clickTarget) ? startItem : new QueueItem(x))
                    .ToArray();

                // table order is the "unshuffled" order
                _unshuffledItems.Clear();
                _unshuffledItems.AddRange(items);

                Items.Clear();
                if (ShuffleEnabled)
                {
                    // the item user double-clicked on always stays on top, the rest is shuffled
                    Items.Add(startItem);
                    foreach (var item in items.Where(x => x != startItem).Shuffle())
                    {
                        Items.Add(item);
                    }
                }
                else
                {
                    foreach (var item in items)
                    {
                        Items.Add(item);
                    }
                }

                if (_settingsService.Live.Player.BeginPlayOnDoubleClick)
                {
                    SetActive(startItem);
                    WeakReferenceMessenger.Default.Send(new Messages.PlayRequested());
                }
                else
                {
                    // stop the playback first if something is playing: otherwise a user who turned off
                    // "begin playback on double-click" would see the old item keep playing after a double-click
                    WeakReferenceMessenger.Default.Send(new Messages.StopRequested());
                    SetActive(startItem);
                }
            }
        }
    }
    
    private void UpdateActiveLyric(double seconds)
    {
        var lines = ActiveItemLyrics?.SyncedLyrics;
        if (lines != null && lines.Count > 0)
        {
            var time = TimeSpan.FromSeconds(seconds);
            var next = lines.FindLast(x => x.Timestamp <= time);
            if (!ReferenceEquals(next, _activeLyric))
            {
                _activeLyric?.IsActive = false;
                _activeLyric = next;
                if (next != null)
                {
                    next.IsActive = true;
                    ActiveLyricChanged?.Invoke(next);
                }
            }
        }
    }
    
    /// <summary>
    /// If item is in queue - makes it active (first match),
    /// otherwise inserts new item in place of current active
    /// </summary>
    private void MediaPlayNow(IMediaItem item)
    {
        if (Active != null && EqualsByLocation(Active.Item, item))
        {
            SetActive(Active); // same item -> restart
        }
        else
        {
            // "Track" objects share one queue, anything else phases out existing content
            if (!IsLocalTrack(item) || (Items.Count > 0 && !IsLocalTrack(Items[0].Item)))
            {
                Items.Clear();
                _unshuffledItems.Clear();
            }
            
            var queueItem = Items.FirstOrDefault(x => EqualsByLocation(x.Item, item));
            if (queueItem == null)
            {
                queueItem = new QueueItem(item);
                
                var idx = ActiveIndex;
                // active is null or the last item -> append (the last one is not played again after the new one)
                // else -> insert in place of active
                Items.Insert(idx >= 0 && idx < Items.Count - 1 ? idx : Items.Count, queueItem);
            }
            
            SetActive(queueItem);
        }
        
        WeakReferenceMessenger.Default.Send(new Messages.PlayRequested());
    }
    
    /// <summary>
    /// Inserts item in front of current (duplicates are allowed) [when supported]
    /// </summary>
    private void MediaAddNext(IMediaItem item)
    {
        if (CanQueue(item))
        {
            var queueItem = new QueueItem(item);
            Items.Insert(ActiveIndex + 1, queueItem);
        }
        else
        {
            MediaPlayNow(item);
        }
    }
    
    /// <summary>
    /// Appends item to queue (duplicates are allowed) [when supported]
    /// </summary>
    private void AddMediaLast(IMediaItem item)
    {
        if (CanQueue(item))
        {
            var queueItem = new QueueItem(item);
            Items.Add(queueItem);
        }
        else
        {
            MediaPlayNow(item);
        }
    }
    
    /// <summary>
    /// Inserts the items as one block in place of current active (in the given order, duplicates are allowed)
    /// and makes the item at "start" active
    /// </summary>
    private void MediaPlayNowMany(IReadOnlyList<IMediaItem> items, int start)
    {
        // "Track" objects share one queue, anything else phases out existing content
        if (Items.Count > 0 && !IsLocalTrack(Items[0].Item))
        {
            Items.Clear();
            _unshuffledItems.Clear();
        }
        
        var entries = items.Select(x => new QueueItem(x)).ToList();
        
        var idx = ActiveIndex;
        // active is null or the last item -> append (the last one is not played again after the new ones)
        // else -> insert in place of active
        var at = idx >= 0 && idx < Items.Count - 1 ? idx : Items.Count;
        foreach (var entry in entries)
        {
            Items.Insert(at++, entry);
        }
        
        SetActive(entries[start]);
        WeakReferenceMessenger.Default.Send(new Messages.PlayRequested());
    }
    
    /// <summary>
    /// Inserts the items as one block in front of current (in the given order, duplicates are allowed) [when supported]
    /// </summary>
    private void MediaAddNextMany(IReadOnlyList<IMediaItem> items)
    {
        if (CanQueue(items[0]))
        {
            var at = ActiveIndex + 1;
            foreach (var item in items)
            {
                Items.Insert(at++, new QueueItem(item));
            }
        }
        else
        {
            MediaPlayNowMany(items, 0);
        }
    }
    
    /// <summary>
    /// Appends the items to queue (in the given order, duplicates are allowed) [when supported]
    /// </summary>
    private void AddMediaLastMany(IReadOnlyList<IMediaItem> items)
    {
        if (CanQueue(items[0]))
        {
            foreach (var item in items)
            {
                Items.Add(new QueueItem(item));
            }
        }
        else
        {
            MediaPlayNowMany(items, 0);
        }
    }
    
    #endregion
    
    #region InternalInteractions
    
    [RelayCommand]
    private void QueueLocateOnDisk(QueueItem? item)
    {
        if (item != null)
        {
            WeakReferenceMessenger.Default.Send(new Messages.LocateRequest(item.Item));
        }
    }
    
    [RelayCommand]
    private void NextItem()
    {
        // a station goes along the table, the rules of the queue (repeat, the end) are for the tracks
        if (!TryStepStation(1))
        {
            AdvanceQueue();
        }
    }
    
    // there is no "previous item" command here: it has special rules, and part of its logic lives outside this view model
    
    [RelayCommand]
    private void QueueSetActive(QueueItem? queueItem)
    {
        if (queueItem != null && Items.Contains(queueItem))
        {
            SetActive(queueItem);
            if (_settingsService.Live.Player.BeginPlayOnDoubleClick)
            {
                WeakReferenceMessenger.Default.Send(new Messages.PlayRequested());
            }
        }
    }
    
    [RelayCommand]
    private void QueuePlayNow(QueueItem? queueItem)
    {
        if (queueItem != null && Items.Contains(queueItem))
        {
            SetActive(queueItem);
            WeakReferenceMessenger.Default.Send(new Messages.PlayRequested());
        }
    }
    
    [RelayCommand]
    private void QueueSkipItem(QueueItem? item)
    {
        if (item != null)
        {
            if (item != Active)
            {
                Items.Remove(item);
            }
            else
            {
                QueueItem? followUp = null;
                if (RepeatMode != Repeat.One)
                {
                    var idx = Items.IndexOf(item);
                    if (idx < Items.Count - 1)
                    {
                        followUp = Items[idx + 1];
                    }
                    else
                    {
                        if (RepeatMode == Repeat.All && Items.Count > 1)
                        {
                            followUp = Items[0];
                        }
                    }
                }
                
                Items.Remove(item);
                
                if (followUp != null)
                {
                    SetActive(followUp);
                }
                else
                {
                    // nothing to move on to: the removed entry must not stay "active"
                    Active = null;
                    WeakReferenceMessenger.Default.Send(new Messages.ActiveItemChanged(null));
                }
            }
        }
    }
    
    /// <summary>
    /// Takes the items out of the queue. When the active item is one of them, the first item that stays after it takes its place
    /// (from the start of the queue when it repeats), as "QueueSkipItem" does for one item
    /// </summary>
    [RelayCommand]
    private void QueueRemoveItems(IReadOnlyList<QueueItem>? items)
    {
        var removed = items?.Where(Items.Contains).ToHashSet();
        if (removed is { Count: > 0 })
        {
            var activeRemoved = Active != null && removed.Contains(Active);
            QueueItem? followUp = null;
            if (activeRemoved && RepeatMode != Repeat.One)
            {
                followUp = Items.Skip(Items.IndexOf(Active!) + 1).FirstOrDefault(x => !removed.Contains(x));
                if (followUp == null && RepeatMode == Repeat.All)
                {
                    followUp = Items.FirstOrDefault(x => !removed.Contains(x));
                }
            }
            
            foreach (var queueItem in removed)
            {
                Items.Remove(queueItem);
            }
            _unshuffledItems.RemoveAll(removed.Contains);
            
            if (activeRemoved)
            {
                if (followUp != null)
                {
                    SetActive(followUp);
                }
                else
                {
                    // nothing to move on to: the removed entry must not stay "active"
                    Active = null;
                    WeakReferenceMessenger.Default.Send(new Messages.ActiveItemChanged(null));
                }
            }
        }
    }
    
    [RelayCommand]
    private void QueueStopAfterItem(QueueItem? item)
    {
        if (item != null && IsLocalTrack(item.Item))
        {
            var target = Items.IndexOf(item);
            if (target >= 0 && target < Items.Count - 1 && target >= ActiveIndex)
            {
                for (var i = Items.Count - 1; i > target; i--)
                {
                    Items.RemoveAt(i);
                }
            }
        }
    }
    
    /// <param name="previousLocation">The place of the item before it was moved, when it was</param>
    private void MediaUpdated(IMediaItem saved, string? previousLocation = null)
    {
        foreach (var queued in Items.Where(x => IsAffected(x.Item, saved, previousLocation)))
        {
            switch (queued.Item)
            {
                case Track track when saved is Track source && !ReferenceEquals(track, source):
                    track.CopyFrom(source);
                    break;
                case RadioStation station when saved is RadioStation source && !ReferenceEquals(station, source):
                    station.Location = source.Location;
                    station.Title = source.Title;
                    station.SubTitle = source.SubTitle;
                    break;
            }
            queued.Refresh();
        }
        
        if (Active != null && IsAffected(Active.Item, saved, previousLocation))
        {
            OnPropertyChanged(nameof(ActiveItemFullName));
            OnPropertyChanged(nameof(ActiveItemAlbum));
            OnPropertyChanged(nameof(ActiveItemDateCreated));
            OnPropertyChanged(nameof(ActiveItemDetails));
            OnPropertyChanged(nameof(ActiveItemCoverArt));
            OnPropertyChanged(nameof(ActiveItemLyrics));
        }
    }
    
    #endregion
    
    /// <summary>
    /// What "next" does for the tracks, and when an item has played to its end: repeat, the next entry, the end of the queue
    /// </summary>
    private void AdvanceQueue()
    {
        var idx = ActiveIndex;
        if (Active != null)
        {
            switch (RepeatMode)
            {
                case Repeat.One:
                    SetActive(Items[idx]);
                    break;
                case Repeat.All:
                    if (idx < Items.Count - 1)
                    {
                        // if last element in queue is not reached -> take next item
                        SetActive(Items[idx + 1]);
                    }
                    else
                    {
                        // otherwise -> begin playback from first item
                        SetActive(Items[0]);
                    }
                    break;
                case Repeat.Off:
                default:
                    if (idx < Items.Count - 1)
                    {
                        // if last element in queue is not reached -> take next item
                        SetActive(Items[idx + 1]);
                    }
                    else
                    {
                        // last item has been reached [stop playback, set position to 0]
                        WeakReferenceMessenger.Default.Send(new Messages.QueueEnded());
                    }
                    break;
            }
        }
    }
    
    /// <summary>
    /// What "previous" does for the tracks: the entry before, the last one when repeating all, else the item starts over
    /// </summary>
    private void StepBackQueue()
    {
        var idx = ActiveIndex;
        if (idx > 0)
        {
            // when not first -> go back 1 step
            SetActive(Items[idx - 1]);
        }
        else
        {
            if (idx == 0 && RepeatMode == Repeat.All)
            {
                // when first and Repeat.All is on: go to the last item
                SetActive(Items[^1]);
            }
            else
            {
                // otherwise (the only item in the queue, or Repeat.One): restart the current item if there is one
                if (idx >= 0)
                {
                    SetActive(Items[idx]);
                }
            }
        }
    }
    
    /// <summary>
    /// A station (a live stream) has no end and no start: "next" and "previous" are the stations around it in the table, repeat does not apply.
    /// The first and the last station are walls: nothing happens there, the station stays active
    /// </summary>
    /// <param name="step">1 = next, -1 = previous</param>
    /// <returns>False when the active item is not a station the table knows: the rules of the queue apply</returns>
    private bool TryStepStation(int step)
    {
        var handled = false;
        
        if (Active?.Item is RadioStation current && StationOrder?.Invoke() is { } order)
        {
            var index = -1;
            for (var i = 0; i < order.Count && index < 0; i++)
            {
                if (order[i].ID == current.ID)
                {
                    index = i;
                }
            }
            
            if (index >= 0)
            {
                handled = true;
                var target = index + step;
                if (target >= 0 && target < order.Count)
                {
                    SetQueueStation(order[target]);
                }
            }
        }
        
        return handled;
    }
    
    /// <summary>
    /// The queue holds one station at a time: the new one takes the place of the old one.
    /// Playback goes on when it was on, and stays paused when it was
    /// </summary>
    private void SetQueueStation(RadioStation station)
    {
        var entry = new QueueItem(station);
        
        Items.Clear();
        _unshuffledItems.Clear();
        Items.Add(entry);
        SetActive(entry);
    }
    
    private void SetActive(QueueItem item)
    {
        Active = item;
        if (IsPlayable(item.Item))
        {
            WeakReferenceMessenger.Default.Send(new Messages.ActiveItemChanged(item.Item));
        }
        else
        {
            DropUnplayable();
        }
    }
    
    private void DropUnplayable()
    {
        if (Active != null)
        {
            foreach (var lostItem in Items.Where(x => x != Active && !IsPlayable(x.Item)).ToList())
            {
                Items.Remove(lostItem);
            }
            QueueSkipItem(Active);
        }
    }
    
    /// <summary>
    /// Takes the items out of the queue. If the active one is among them, playback stops and nothing stays active
    /// </summary>
    private void RemoveFromQueue(List<QueueItem> removed)
    {
        if (removed.Count > 0)
        {
            if (Active != null && removed.Contains(Active))
            {
                WeakReferenceMessenger.Default.Send(new Messages.StopRequested());
                Active = null;
                WeakReferenceMessenger.Default.Send(new Messages.ActiveItemChanged(null));
            }
            foreach (var queueItem in removed)
            {
                Items.Remove(queueItem);
            }
        }
    }
    
    private void OnPlaybackLost(IMediaItem item)
    {
        // the player gave up on the file (its drive was disconnected): it can not stay in the queue, nor stay the active item
        RemoveFromQueue(Items.Where(x => IsSameItem(x.Item, item)).ToList());
    }
    
    private void OnDrivesChanged(IReadOnlyList<string> mounts)
    {
        // the monitor runs on its own thread: the queue is touched on the UI one
        Dispatcher.UIThread.Post(() => _ = RemoveUnreachableAsync(mounts));
    }
    
    /// <summary>
    /// Takes out the tracks that live on the drives that came or went, if their files can not be read any more
    /// </summary>
    private async Task RemoveUnreachableAsync(IReadOnlyList<string> mounts)
    {
        var affected = new List<ItemLocation<QueueItem>>();
        foreach (var entry in Items)
        {
            if (entry.Item is Track { Data: { } data } && DriveMonitorService.IsOn(data.Location, mounts))
            {
                affected.Add(new ItemLocation<QueueItem>(entry, data.Location));
            }
        }
        
        if (affected.Count > 0)
        {
            // the disk is asked off the UI thread: a drive on its way out can answer slowly
            var lost = await Task.Run(() =>
            {
                return affected
                    .Where(x => !DriveMonitorService.IsReachable(x.Location)).Select(x => x.Item)
                    .ToList();
            });
            
            // the item that plays is the player's to report (it stops, the user is told): it leaves through "OnPlaybackLost"
            RemoveFromQueue(_playerService.Playing ? lost.Where(x => x != Active).ToList() : lost);
        }
    }
    
    /// <summary>
    /// Local files are checked again at the door: a file that is gone never enters the queue
    /// </summary>
    private static bool IsPlayable(IMediaItem item)
    {
        if (item is Track track)
        {
            // the flag is from when the row was loaded: look at the disk again
            if (track.Data == null || !File.Exists(track.Data.Location))
            {
                track.Inaccessible = true;
            }
            return !track.Inaccessible;
        }
        else
        {
            return true;
        }
    }
    private bool CanQueue(IMediaItem item) => IsLocalTrack(item) && (Items.Count == 0 || IsLocalTrack(Items[0].Item));
    private static bool IsLocalTrack(IMediaItem item) => item is Track;
    private static bool EqualsByLocation(IMediaItem first, IMediaItem second) => string.Equals(first.Location, second.Location, SCM);
    private static bool IsSameItem(IMediaItem first, IMediaItem second) => first is RadioStation a && second is RadioStation b
        ? a.ID == b.ID
        : EqualsByLocation(first, second);
    private static bool IsAffected(IMediaItem item, IMediaItem saved, string? previousLocation) => IsSameItem(item, saved)
        || (previousLocation != null && string.Equals(item.Location, previousLocation, SCM));
}