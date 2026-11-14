using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using MusicWaffle.Core.Audio.Models;
using MusicWaffle.Core.Database.Library;
using MusicWaffle.Core.Diagnostics;
using MusicWaffle.Desktop.Models.Messages;
using MusicWaffle.Desktop.Models.Player;
using MusicWaffle.Desktop.Models.Player.Lyrics;
using MusicWaffle.Desktop.Models.Settings;
using MusicWaffle.Desktop.Models.UI;
using MusicWaffle.Desktop.Services;
using MusicWaffle.Desktop.Services.App;
using MusicWaffle.Desktop.Services.Files;
using MusicWaffle.Desktop.Services.Formatting;
using MusicWaffle.Desktop.Services.Library;
using PlayerService = MusicWaffle.Desktop.Services.Playback.PlayerService;

namespace MusicWaffle.Desktop.ViewModels.Main.Body;

internal partial class QueueViewModel : ViewModelBase,
    IRecipient<Messages.QueueRequest>,
    IRecipient<Messages.QueueRebuildRequest>,
    IRecipient<Messages.ItemEnded>,
    IRecipient<Messages.ItemDeleted>
{
    public event Action<SyncLyricLine>? ActiveLyricChanged;
    public ObservableCollection<QueueItem> Items { get; } = [];
    public int ActiveIndex => Active != null ? Items.IndexOf(Active) : -1;
    public bool ActiveItemIsSeekable => ActiveItemDuration > 0d;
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
                // local item -> when subtitle (artist) & title are present -> show "artist - title"
                if (IsLocalTrack(Active.Item))
                {
                    if (!string.IsNullOrWhiteSpace(Active.Item.SubTitle)
                        && !string.IsNullOrWhiteSpace(Active.Item.Title))
                    {
                        return $"{Active.Item.SubTitle} - {Active.Item.Title}";
                    }
                    else
                    {
                        // local item, either prop is empty -> show filename
                        return $"{(Active.Item as Track)!.Data?.Filename}";
                    }
                }
                else
                {
                    // non-local item -> live data from the stream when present;
                    // else stored title + [genre/book name/podcast name/series name]
                    return !string.IsNullOrWhiteSpace(_playerService.NowPlaying)
                        ? _playerService.NowPlaying
                        : $"{_playerService.StreamName ?? Active.Item.Title} [{Active.Item.SubTitle}]";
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
                return string.Empty;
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
    public TrackLyrics? ActiveItemLyrics => (Active?.Item as Track)?.Lyrics;
    public AppSettings.GUISettings GUISettings => _settingsService.Live.GUI;
    public string PlaylistsDirectory => _settingsService.Live.General.PlaylistsDirectory;
    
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
    
    [ObservableProperty] private Repeat _repeatMode;
    [ObservableProperty] private bool _shuffleEnabled;
    [ObservableProperty] private bool _lyricEditMode;
    [ObservableProperty] private string _editableLyricsText = string.Empty;
    
    private static readonly StringComparison SCM = OperatingSystem.IsLinux() ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
    private ActiveSession? _restoringSession; // saved session whose queue is/may be loading
    private readonly List<QueueItem> _unshuffledItems = [];
    private readonly PlayerService _playerService;
    private readonly SettingsService _settingsService;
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
            }
        };
        
        WeakReferenceMessenger.Default.RegisterAll(this);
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
    
    public void Receive(Messages.QueueRebuildRequest message)
    {
        RebuildQueue(message.Items, message.Start);
    }

    public void Receive(Messages.ItemEnded message)
    {
        if (message.Item.Duration > 0 && message.Item is Track t && IsPlayable(t))
        {
            // this event only occurs when item has reached end of stream (position >= duration)
            TrackManagerService.IncrementPlayCount(t);
            WeakReferenceMessenger.Default.Send(new Messages.QueueRequest(t, TableAction.UpdateItem));
        }
        // only the active item can end; anything else is a stale message
        if (Active != null && ReferenceEquals(Active.Item, message.Item))
        {
            NextItem();
        }
    }
    
    public void Receive(Messages.ItemDeleted message)
    {
        var removed = Items.Where(x => IsSameItem(x.Item, message.Item)).ToList();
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
    
    public List<PlaylistEntry> GetPlaylistEntries()
    {
        return Items
            .Where(x => x.Item is Track)
            .Select(x => new PlaylistEntry(x.Item.Location, x.Item.Title, x.Item.SubTitle, x.Item.Duration))
            .ToList();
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
        // when active is empty OR only 2 items in the queue -> nothing to shuffle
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
                // known items order restored, added items appended to the end of existing list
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
            session.ActiveItemPosition = _playerService.Position;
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
                    if (_settingsService.Live.Player.SaveActiveTrackPlaytime)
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
                // when first && Repat.All -> go to last item
                SetActive(Items[^1]);
            }
            else
            {
                // otherwise - either the only item in queue or Repeat.One
                // -> check if any items, and if any items
                // --> restart playback of current item
                if (idx >= 0)
                {
                    SetActive(Items[idx]);
                }
            }
        }
    }
    
    /// <summary>
    /// Cleans and builds queue from given collection & highlighted (targeted) item
    /// </summary>
    private void RebuildQueue(IEnumerable<IMediaItem> values, IMediaItem clickTarget)
    {
        if (IsPlayable(clickTarget)) // validate if clickTarget is playable; defaults to TRUE for non-file items 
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
                    // safeguard: if item is currently playing - stop the playback, then set new active
                    // otherwise it might confuse the user, as they had item playing, then disabled the setting, double-clicked - and it kept on playing!
                    WeakReferenceMessenger.Default.Send(new Messages.StopRequested());
                    SetActive(startItem);
                }
            }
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
                // active is null -> insert last
                // else -> insert in place of active
                Items.Insert(idx >= 0 ? idx : Items.Count, queueItem);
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
    
    #endregion
    
    #region InternalInteractions
    
    private void MediaUpdated(IMediaItem saved)
    {
        foreach (var queued in Items.Where(x => IsSameItem(x.Item, saved)))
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
        
        if (Active != null && IsSameItem(Active.Item, saved))
        {
            OnPropertyChanged(nameof(ActiveItemFullName));
            OnPropertyChanged(nameof(ActiveItemAlbum));
            OnPropertyChanged(nameof(ActiveItemDateCreated));
            OnPropertyChanged(nameof(ActiveItemDetails));
            OnPropertyChanged(nameof(ActiveItemCoverArt));
            OnPropertyChanged(nameof(ActiveItemLyrics));
        }
    }
    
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
    
    // <previous item> command isn't here - special rules, logic governed outside of VM as well
    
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
    
    [RelayCommand]
    private void SaveQueueAsPlaylist()
    {
        var entries = GetPlaylistEntries();
        if (entries.Count > 0)
        {
            try
            {
                // named by date and time: the title can be changed in the playlist's properties
                var name = $"{DateTime.Now:yyyy-MM-dd HH-mm-ss}";
                var path = FileConverterService.GetFreePath(PlaylistsDirectory, name, ".m3u8");
                
                PlaylistManagerService.Write(path, name, entries);
                WeakReferenceMessenger.Default.Send(new Messages.FolderContentChanged(PlaylistsDirectory));
            }
            catch (Exception ex)
            {
                Log.Write(LogType.ERROR, $"[QueueViewModel] Failed to save the queue as a playlist: '{ex.Message}'");
            }
        }
    }
    
    #endregion
    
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
}