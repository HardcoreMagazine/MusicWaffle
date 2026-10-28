using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using MusicWaffle.Core.Audio.Models;
using MusicWaffle.Desktop.Models.Player;
using MusicWaffle.Desktop.Models.Queue;

namespace MusicWaffle.Desktop.ViewModels.Main.Body;

internal partial class QueueViewModel : ViewModelBase
{
    public ObservableCollection<QueueItem> Items { get; } = [];
    public int ActiveIndex => Active != null ? Items.IndexOf(Active) : -1;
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
    public string ActiveItemFullName
    {
        get
        {
            if (Active != null)
            {
                // local item -> when subtitle (artist) & title are present -> show "artist - title"
                if (IsLocalTrack(Active.Item))
                {
                    if (string.IsNullOrWhiteSpace(Active.Item.SubTitle)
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
                    // non-local item -> show title + [genre/book name/podcast name/series name]
                    return $"{Active.Item.Title} [{Active.Item.SubTitle}]";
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
                    return $"{Active.Item.Location}";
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
                       $"{Services.TimeConverterService.DoubleToTimeString(track.Data?.Duration ?? 0d)}";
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
    
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ActiveIndex))]
    [NotifyPropertyChangedFor(nameof(ActiveItemFullName))]
    [NotifyPropertyChangedFor(nameof(ActiveItemAlbum))]
    [NotifyPropertyChangedFor(nameof(ActiveItemDateCreated))]
    [NotifyPropertyChangedFor(nameof(ActiveItemDetails))]
    [NotifyPropertyChangedFor(nameof(ActiveItemCoverArt))]
    private QueueItem? _active;
    
    [ObservableProperty] private Repeat _repeatMode;
    [ObservableProperty] private bool _shuffleEnabled;
    
    private static readonly StringComparison SCM = OperatingSystem.IsLinux() ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
    private readonly List<QueueItem> _unshuffledItems = [];
    
    public QueueViewModel()
    {
        RepeatMode = Repeat.Off;
        ShuffleEnabled = false;
        
        Items.CollectionChanged += (_, _) => OnPropertyChanged(nameof(ActiveIndex));
        WeakReferenceMessenger.Default.RegisterAll(this);
    }
    
    partial void OnActiveChanged(QueueItem? oldValue, QueueItem? newValue)
    {
        oldValue?.IsActive = false;
        newValue?.IsActive = true;
    }
    
    partial void OnShuffleEnabledChanged(bool value)
    {
        if (Items.Count > 1 && Active != null)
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
                var known = _unshuffledItems.Where(Items.Contains).ToList();
                
                // known items order restored, added items appended to the end of existing list
                reorderedItems = [.. known, .. Items.Where(q => !known.Contains(q))];
            }
            
            Items.Clear();
            foreach (var item in reorderedItems)
            {
                Items.Add(item);
            }
        }
    }
    
    #region ExternalInteractions
    
    /// <summary>
    /// Cleans and builds queue from given collection & highlighted (targeted) item
    /// </summary>
    public void RebuildQueue(IEnumerable<IMediaItem> values, IMediaItem highlight)
    {
        // not all object types can be queued
        if (!IsLocalTrack(highlight))
        {
            MediaPlayNow(highlight);
        }
        else
        {
            Items.Clear();
            _unshuffledItems.Clear();
            
            if (ShuffleEnabled)
            {
                // when rebuilding fresh, the item user double-clicked on should always stay on top
                Items.Add(new QueueItem(highlight));
                // then the rest, shuffled
                foreach (var item in values.Where(x => ReferenceEquals(x, highlight)).Shuffle())
                {
                    Items.Add(new QueueItem(item));
                }
            }
            else
            {
                // otherwise use the order initially provided from the table
                foreach (var item in values)
                {
                    Items.Add(new QueueItem(item));
                }
            }
            
            _unshuffledItems.AddRange(Items);
        }
    }
    
    /// <summary>
    /// If item is in queue - makes it active (first match),
    /// otherwise inserts new item in place of current active
    /// </summary>
    public void MediaPlayNow(IMediaItem item)
    {
        if (Active != null && EqualsByLocation(Active.Item, item))
        {
            SetActive(Active);
        }
        else
        {
            // "Track" objects share one queue, anything else phases out existing content
            if (!IsLocalTrack(item) || (Items.Count > 0 && !IsLocalTrack(Items[0].Item)))
            {
                Items.Clear();
            }
            
            var queueItem = Items.FirstOrDefault(x => EqualsByLocation(x.Item, item));
            if (queueItem == null)
            {
                queueItem = new QueueItem(item);
                var idx = ActiveIndex;
                Items.Insert(idx >= 0 ? idx : Items.Count, queueItem);   // in front of the active item: what was playing comes up next
            }
            
            SetActive(queueItem);
            //TODO play / restart playback of current item
            // WeakReferenceMessenger.Default.Send();
        }
    }
    
    /// <summary>
    /// Inserts item in front of current (duplicates are allowed) [when supported]
    /// </summary>
    public void MediaAddNext(IMediaItem item)
    {
        if (CanQueue(item))
        {
            var idx = ActiveIndex;
            Items.Insert(idx >= 0 ? idx + 1 : 0, new QueueItem(item));
        }
    }
    
    /// <summary>
    /// Appends item to queue (duplicates are allowed) [when supported]
    /// </summary>
    public void AddMediaLast(IMediaItem item)
    {
        if (CanQueue(item))
        {
            Items.Add(new QueueItem(item));
        }
    }
    
    public void PreviousItem()
    {
        var idx = ActiveIndex;
        if (idx > 0)
        {
            // if not the first item -> go back 1 step
            SetActive(Items[idx - 1]);
        }
        else
        {
            if (idx == 0 && RepeatMode == Repeat.All)
            {
                // if first item && Repat.All -> go to last item
                SetActive(Items[^1]);
            }
        }
    }
    
    #endregion
    
    #region InternalInteractions
    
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
                        // last item has been reached
                        //TODO notify queue ended/stop playback
                    }
                    break;
            }
        }
    }
    
    // previous item command isn't here - special rules
    
    [RelayCommand]
    private void QueuePlayNow(QueueItem? queueItem)
    {
        if (queueItem != null && Items.Contains(queueItem))
        {
            SetActive(queueItem);
            // WeakReferenceMessenger.Default.Send();
        }
    }
    
    [RelayCommand]
    private void QueueSkipItem(QueueItem? item)
    {
        if (item != null && Items.Contains(item))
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
    
    #endregion
    
    private void SetActive(QueueItem item)
    {
        Active = item;
        //TODO notify active changed
    }

    private bool CanQueue(IMediaItem item) => IsLocalTrack(item) && (Items.Count == 0 || IsLocalTrack(Items[0].Item));
    private static bool IsLocalTrack(IMediaItem item) => item is Track;
    private static bool EqualsByLocation(IMediaItem first, IMediaItem second) => string.Equals(first.Location, second.Location, SCM);
}