using System;
using MusicWaffle.Core.Audio.Models.Playback;
using MusicWaffle.Desktop.Models.Player;
using MusicWaffle.Plugins;
using MusicWaffle.Plugins.Models;
using MusicWaffle.Plugins.Services;
using PlaybackState = MusicWaffle.Plugins.Models.PlaybackState;

namespace MusicWaffle.Desktop.Services.Plugins;

/// <summary>
/// Events for one plugin: raised on a thread pool thread, in order, one handler at a time; a handler that throws is logged and skipped.
/// What the plugin gets is a snapshot taken when the event happened: the objects change before the plugin gets its turn
/// </summary>
internal sealed class PluginEvents : IPluginEvents, IDisposable
{
    public event Action<MediaItemInfo?>? ActiveItemChanged
    {
        add
        {
            _permissions.Require(PluginPermission.PlaybackRead);
            _activeItemChanged += value;
        }
        remove => _activeItemChanged -= value;
    }
    
    public event Action<PlaybackState>? PlaybackStateChanged
    {
        add
        {
            _permissions.Require(PluginPermission.PlaybackRead);
            _playbackStateChanged += value;
        }
        remove => _playbackStateChanged -= value;
    }
    
    public event Action<MediaItemInfo>? ItemEnded
    {
        add
        {
            _permissions.Require(PluginPermission.PlaybackRead);
            _itemEnded += value;
        }
        remove => _itemEnded -= value;
    }
    
    public event Action<TrackInfo>? TrackChanged
    {
        add
        {
            _permissions.Require(PluginPermission.PlaybackRead);
            _trackChanged += value;
        }
        remove => _trackChanged -= value;
    }
    
    public event Action? QueueChanged
    {
        add
        {
            _permissions.Require(PluginPermission.PlaybackRead);
            _queueChanged += value;
        }
        remove => _queueChanged -= value;
    }
    
    private readonly PluginEventHub _hub;
    private readonly PluginPermissions _permissions;
    private readonly IPluginLog _log;
    private readonly PluginSerialQueue _queue = new();
    private Action<MediaItemInfo?>? _activeItemChanged;
    private Action<PlaybackState>? _playbackStateChanged;
    private Action<MediaItemInfo>? _itemEnded;
    private Action<TrackInfo>? _trackChanged;
    private Action? _queueChanged;
    
    public PluginEvents(PluginEventHub hub, PluginPermissions permissions, IPluginLog log)
    {
        _hub = hub;
        _permissions = permissions;
        _log = log;
        
        _hub.ActiveItemChanged += OnActiveItemChanged;
        _hub.StateChanged += OnStateChanged;
        _hub.ItemEnded += OnItemEnded;
        _hub.TrackChanged += OnTrackChanged;
        _hub.QueueChanged += OnQueueChanged;
    }
    
    public void Dispose()
    {
        _hub.ActiveItemChanged -= OnActiveItemChanged;
        _hub.StateChanged -= OnStateChanged;
        _hub.ItemEnded -= OnItemEnded;
        _hub.TrackChanged -= OnTrackChanged;
        _hub.QueueChanged -= OnQueueChanged;
        
        _queue.Dispose();
        _activeItemChanged = null;
        _playbackStateChanged = null;
        _itemEnded = null;
        _trackChanged = null;
        _queueChanged = null;
    }
    
    // the hub raises on the UI thread: the snapshots are taken there, the plugin's handlers run elsewhere
    
    private void OnActiveItemChanged(IMediaItem? item)
    {
        if (_activeItemChanged != null)
        {
            var info = PluginMapper.ToMediaItemInfo(item);
            _queue.Post(() => Raise(_activeItemChanged, info, nameof(ActiveItemChanged)), OnQueueError);
        }
    }
    
    private void OnStateChanged(PlaybackState state)
    {
        if (_playbackStateChanged != null)
        {
            _queue.Post(() => Raise(_playbackStateChanged, state, nameof(PlaybackStateChanged)), OnQueueError);
        }
    }
    
    private void OnItemEnded(IMediaItem item)
    {
        if (_itemEnded != null && PluginMapper.ToMediaItemInfo(item) is { } info)
        {
            _queue.Post(() => Raise(_itemEnded, info, nameof(ItemEnded)), OnQueueError);
        }
    }
    
    private void OnTrackChanged(Track track)
    {
        if (_trackChanged != null && PluginMapper.ToTrackInfo(track) is { } info)
        {
            _queue.Post(() => Raise(_trackChanged, info, nameof(TrackChanged)), OnQueueError);
        }
    }
    
    private void OnQueueChanged()
    {
        if (_queueChanged != null)
        {
            _queue.Post(RaiseQueueChanged, OnQueueError);
        }
    }
    
    private void RaiseQueueChanged()
    {
        var handlers = _queueChanged;
        if (handlers != null)
        {
            foreach (var handler in handlers.GetInvocationList())
            {
                try
                {
                    ((Action)handler)();
                }
                catch (Exception ex)
                {
                    _log.Error($"A handler of {nameof(QueueChanged)} failed", ex);
                }
            }
        }
    }
    
    private void Raise<T>(Action<T>? handlers, T argument, string name)
    {
        if (handlers != null)
        {
            foreach (var handler in handlers.GetInvocationList())
            {
                try
                {
                    ((Action<T>)handler)(argument);
                }
                catch (Exception ex)
                {
                    _log.Error($"A handler of {name} failed", ex);
                }
            }
        }
    }
    
    private void OnQueueError(Exception ex)
    {
        _log.Error("Events failed", ex);
    }
}
