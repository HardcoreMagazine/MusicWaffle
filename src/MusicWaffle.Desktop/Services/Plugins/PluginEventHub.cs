using System;
using System.Collections.Specialized;
using CommunityToolkit.Mvvm.Messaging;
using MusicWaffle.Core.Audio.Models.Playback;
using MusicWaffle.Desktop.Models.Messages;
using MusicWaffle.Desktop.Models.Player;
using MusicWaffle.Desktop.ViewModels.Main.Body;
using PlayerService = MusicWaffle.Desktop.Services.Playback.PlayerService;
using PlaybackState = MusicWaffle.Plugins.Models.PlaybackState;

namespace MusicWaffle.Desktop.Services.Plugins;

/// <summary>
/// Hears the player and the queue once, for all plugins: it knows the active item and the playback state
/// (the plugins come and go, the active item stays) and raises the events on the thread that changed it (the UI thread).
/// The plugins get their own copy of every event, see "PluginEvents"
/// </summary>
internal sealed class PluginEventHub :
    IRecipient<Messages.ActiveItemChanged>,
    IRecipient<Messages.ItemEnded>,
    IRecipient<Messages.QueueRequest>
{
    public event Action<IMediaItem?>? ActiveItemChanged;
    public event Action<PlaybackState>? StateChanged;
    public event Action<IMediaItem>? ItemEnded;
    public event Action<Track>? TrackChanged;
    public event Action? QueueChanged;
    
    /// <summary>
    /// Null when nothing is selected for playback
    /// </summary>
    public IMediaItem? ActiveItem
    {
        get
        {
            lock (_activeItemLock)
            {
                return _activeItem;
            }
        }
    }
    
    private readonly PlayerService _player;
    private readonly object _activeItemLock = new();
    private IMediaItem? _activeItem;
    
    public PluginEventHub(PlayerService player, QueueViewModel queue)
    {
        _player = player;
        
        _player.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(PlayerService.Playing))
            {
                StateChanged?.Invoke(GetState());
            }
        };
        queue.Items.CollectionChanged += OnQueueChanged;
        
        WeakReferenceMessenger.Default.RegisterAll(this);
    }
    
    public PlaybackState GetState()
    {
        if (_player.Playing)
        {
            return PlaybackState.Playing;
        }
        // a station that is paused is behind its live edge: its position is below 0
        return _player.Position != 0d ? PlaybackState.Paused : PlaybackState.Stopped;
    }
    
    public void Receive(Messages.ActiveItemChanged message)
    {
        lock (_activeItemLock)
        {
            _activeItem = message.Item;
        }
        
        ActiveItemChanged?.Invoke(message.Item);
    }
    
    public void Receive(Messages.ItemEnded message)
    {
        ItemEnded?.Invoke(message.Item);
    }
    
    public void Receive(Messages.QueueRequest message)
    {
        if (message is { Action: TableAction.UpdateItem, Item: Track track })
        {
            TrackChanged?.Invoke(track);
        }
    }
    
    private void OnQueueChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        QueueChanged?.Invoke();
    }
}
