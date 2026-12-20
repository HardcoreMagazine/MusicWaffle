using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Messaging;
using MusicWaffle.Core.Audio.Models.Clips;
using MusicWaffle.Core.Audio.Models.Playback;
using MusicWaffle.Core.Audio.Output;
using MusicWaffle.Core.Audio.Players;
using MusicWaffle.Core.Database.Models;
using MusicWaffle.Core.Diagnostics;
using MusicWaffle.Desktop.Models.Messages;
using MusicWaffle.Desktop.Models.Player;
using MusicWaffle.Desktop.Models.UI;
using MusicWaffle.Desktop.Services.App;
using MusicWaffle.Desktop.Services.Files;
using MusicWaffle.Desktop.Services.Library;

namespace MusicWaffle.Desktop.Services.Playback;

internal sealed partial class PlayerService : ObservableObject, IDisposable, 
    IRecipient<Messages.ActiveItemChanged>,
    IRecipient<Messages.PlayRequested>,
    IRecipient<Messages.StopRequested>,
    IRecipient<Messages.QueueEnded>,
    IRecipient<Messages.TrackTwoStageUpdate>,
    IRecipient<Messages.PlaybackDeviceChanged>,
    IRecipient<Messages.PauseRequested>
{
    /// <summary>
    /// The file that was playing cannot be read any more (its drive was disconnected): playback is stopped. Raised on the UI thread
    /// </summary>
    public event Action<IMediaItem>? PlaybackLost;
    public double LastVolume => _lastVolume;
    
    [ObservableProperty] private bool _playing = false;
    [ObservableProperty] private double _position = 0d; // read-only for outsiders: use Seek()
    [ObservableProperty] private double _bufferedSeconds = 0d; // a station: how much of it is held in memory (the length of the seek bar)
    [ObservableProperty] private double _volume;
    [ObservableProperty] private bool _muted;
    [ObservableProperty] private string? _nowPlaying; // live "artist - title" sent by the stream
    [ObservableProperty] private string? _streamName; // station name sent by the stream
    [ObservableProperty] private int _streamBitRate = 0; // a station: kilobits per second, measured from the stream; 0 = not yet known
    
    // the position of a playing file changes on every tick: the same position for this many ticks (2 seconds) means the playback stalled
    private const int StallTicks = 20;
    private static readonly TimeSpan LossCheckTimeout = TimeSpan.FromSeconds(2);
    private static readonly StringComparison SCM = OperatingSystem.IsLinux() ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
    // the synced lyrics follow this clock; "Normal": layout and render work must not delay its ticks
    private readonly DispatcherTimer _timer = new(DispatcherPriority.Normal)
    {
        Interval = TimeSpan.FromMilliseconds(100)
    };
    private SettingsService SettingsService { get; init; }
    private Dictionary<NavigationTarget, IPlayer> _players = [];
    private IPlayer? _player; // current active player
    private IMediaItem? _activeItem;
    private double _lastVolume;
    private double _tickPosition = -1d; // the position of the file on the last tick
    private int _stalledTicks = 0;
    private bool _checkingLoss = false; // the playing file is being checked
    
    public PlayerService(SettingsService settingsService)
    {
        SettingsService = settingsService;
        
        _players = CreatePlayers(SettingsService.Live.Player.PlaybackDeviceId);
        SetVolume();
        
        _timer.Tick += (_, _) => OnTick();
        DriveMonitorService.Changed += OnDrivesChanged;
        WeakReferenceMessenger.Default.RegisterAll(this);
    }
    
    partial void OnPlayingChanged(bool value)
    {
        if (value) // true -> play|resume
        {
            if (_player != null && _activeItem != null)
            {
                if (_player.State == PlaybackState.Paused)
                {
                    _player.Resume();
                    _timer.Start();
                }
                else
                {
                    Start(_player, _activeItem);
                    UpdatePlayedAt(_activeItem);
                }
            }
            else
            {
                // nothing to play -> push the toggle back on the UI thread
                Dispatcher.UIThread.Post(() => Playing = false);
            }
        }
        else // false -> pause|stop
        {
            if (_player?.State == PlaybackState.Playing)
            {
                _player.Pause();
            }
            else
            {
                _player?.Stop();
            }
            
            // a paused station goes on to be buffered: its seek bar goes on as well
            if (_player is not SoundFlowRadioPlayer { State: PlaybackState.Paused })
            {
                _timer.Stop();
            }
        }
    }
    
    partial void OnVolumeChanged(double value)
    {
        if (Muted && value > 0d)
        {
            // muted: any change is forced back to 0
            Dispatcher.UIThread.Post(() => Volume = 0d);
        }
        else
        {
            SetVolume();
        }
    }

    partial void OnMutedChanged(bool value)
    {
        if (value) // true -> mute
        {
            _lastVolume = Volume;
            Volume = 0d;
        }
        else // else -> un-mute
        {
            Volume = _lastVolume;
        }
    }
    
    public void Receive(Messages.ActiveItemChanged message)
    {
        SetActiveItem(message.Item);
    }
    
    public void Receive(Messages.PlayRequested message)
    {
        if (_activeItem != null && !Playing)
        {
            Playing = true;
        }
    }
    
    public void Receive(Messages.StopRequested message)
    {
        if (_activeItem != null)
        {
            Stop();
        }
    }
    
    public void Receive(Messages.QueueEnded message)
    {
        Stop();
    }

    public void Receive(Messages.TrackTwoStageUpdate message)
    {
        if (message.Begin)
        {
            // update begun
            if (IsActiveTrack(message.Track) && _player is not SoundFlowPlayer { HoldsFile: false })
            {
                // the engine keeps the file open: release it, the position goes to the next start
                // (a file that was read into memory is not held: it plays on)
                _timer.Stop();
                _player?.Stop();
            }
        }
        else
        {
            // update finished
            // only a player that was stopped by "begun" starts again
            if (IsActiveTrack(message.Track) 
                && _player is { State: PlaybackState.Stopped } 
                && _activeItem != null && Playing)
            {
                Start(_player, _activeItem);
            }
        }
    }
    
    public void Receive(Messages.PlaybackDeviceChanged message)
    {
        _timer.Stop();
        ReleasePlayers();
        
        _players = CreatePlayers(SettingsService.Live.Player.PlaybackDeviceId);
        SetVolume();
        
        _player = ResolvePlayer(_activeItem);
        if (Playing)
        {
            if (_player != null && _activeItem != null)
            {
                Start(_player, _activeItem);
            }
            else
            {
                Playing = false;
            }
        }
    }
    
    public void Receive(Messages.PauseRequested message)
    {
        Playing = false;
    }
    
    public void Dispose()
    {
        _timer.Stop();
        DriveMonitorService.Changed -= OnDrivesChanged;
        _activeItem = null;
        ReleasePlayers();
        WeakReferenceMessenger.Default.UnregisterAll(this);
    }
    
    public void Seek(double seconds)
    {
        // a file: its duration; a station: the part of it that is held in memory
        var radio = _player as SoundFlowRadioPlayer;
        var length = radio != null
            ? radio.BufferedSeconds
            : _activeItem?.Duration ?? 0d;
        if (_player != null && length > 0d)
        {
            // a file is counted from its start, a station back from its live edge (0 is the live edge, the oldest part is minus its length)
            seconds = radio != null
                ? Math.Clamp(seconds, -length, 0d)
                : Math.Clamp(seconds, 0d, length - 0.01d);
            if (_player.State is PlaybackState.Playing or PlaybackState.Paused)
            {
                _player.Position = seconds;
            }
            // stopped: applied by Start()
            Position = seconds;
        }
    }
    
    /// <summary>
    /// Writes the last seconds of the station that is playing (all that is held, if less) to the stream as MP3, on a thread-pool thread.
    /// Returns the length and the bitrate (kilobits per second) of what was written. Fails when no station is playing or nothing is held yet
    /// </summary>
    public Task<RadioClipResult> WriteRadioClipAsync(double seconds, Stream destination, IProgress<double>? progress, CancellationToken token)
    {
        var radio = _player as SoundFlowRadioPlayer ?? throw new InvalidOperationException("No station is playing");
        return Task.Run(() => radio.WriteClip(seconds, destination, progress, token), token);
    }
    
    public void Stop()
    {
        _timer.Stop();
        _player?.Stop();
        Position = 0d;
        BufferedSeconds = 0d;
        StreamBitRate = 0;
        Playing = false;
    }
    
    /// <summary>
    /// Equalizer, balance or speed changed (SettingsService.Live.Effects): the playing track hears it at once
    /// </summary>
    public void RefreshEffects()
    {
        if (_players.TryGetValue(NavigationTarget.LocalComputer, out var player) && player is SoundFlowPlayer local)
        {
            local.SetEffects(SettingsService.Live.Effects);
        }
    }
    
    private Dictionary<NavigationTarget, IPlayer> CreatePlayers(string? device)
    {
        AudioHost.DeviceId = device;
        var local = new SoundFlowPlayer();
        local.SetEffects(SettingsService.Live.Effects); // load effects
        
        var radio = new SoundFlowRadioPlayer();
        radio.NowPlayingChanged += value => Dispatcher.UIThread.Post(() => NowPlaying = value);
        radio.StationNameChanged += value => Dispatcher.UIThread.Post(() => StreamName = value);
        
        return new Dictionary<NavigationTarget, IPlayer>
        {
            [NavigationTarget.LocalComputer] = local,
            [NavigationTarget.OnlineRadio] = radio,
        };
    }
    
    private IPlayer? ResolvePlayer(IMediaItem? item)
    {
        return item != null && GetPlayerKey(item) is { } key && _players.TryGetValue(key, out var player)
            ? player
            : null;
    }
    
    private void ReleasePlayers()
    {
        foreach (var player in _players.Values)
        {
            player.Stop();
            (player as IDisposable)?.Dispose();
        }
        _players.Clear();
        _player = null;
    }
    
    private void SetActiveItem(IMediaItem? item)
    {
        // silence the old item first: the new one may belong to another player
        _timer.Stop();
        _player?.Stop();
        Position = 0d;
        BufferedSeconds = 0d;
        StreamBitRate = 0;
        
        _player = ResolvePlayer(item);
        _activeItem = _player != null ? item : null;
        
        if (Playing)
        {
            if (_player != null && _activeItem != null)
            {
                Start(_player, _activeItem);
                UpdatePlayedAt(_activeItem);
            }
            else
            {
                Dispatcher.UIThread.Post(() => Playing = false); // no player for the item
            }
        }
    }
    
    private void Start(IPlayer player, IMediaItem item)
    {
        _tickPosition = -1d;
        _stalledTicks = 0;
        _timer.Start();
        if (Position > 0d && item.Duration > 0d)
        {
            player.Position = Position; // seek called while stopped || carried over by a playback device change
        }
        if (player is SoundFlowRadioPlayer radio)
        {
            radio.BufferMinutes = SettingsService.Live.Player.RadioBufferMinutes;
        }
        player.Play(item);
    }
    
    private void OnTick()
    {
        if (_player != null && _activeItem != null)
        {
            if (_player.State is PlaybackState.Playing or PlaybackState.Paused)
            {
                // not a live stream, and the position reached the end of the file: the item has ended
                if (_player.Duration > 0d && _player.Position >= _player.Duration)
                {
                    // this is needed because ATL.Track reports approximate durations (bad metadata, headers, etc.),
                    // while the decoder reads the file and reports the real one
                    OnItemEnded();
                }
                else
                {
                    // the length of the bar of a station first: a position that is past the old length would be cut to it
                    BufferedSeconds = (_player as SoundFlowRadioPlayer)?.BufferedSeconds ?? 0d;
                    Position = _player.Position;
                    StreamBitRate = (_player as SoundFlowRadioPlayer)?.BitRate ?? 0;
                    if (_activeItem is Track { Data: { } data } track && IsStalled(_player))
                    {
                        _ = ConfirmLossAsync(track, data.Location);
                    }
                }
            }
            else
            {
                // the engine went idle or timed out
                OnItemEnded();
            }
        }
        else
        {
            _timer.Stop();
        }
    }
    
    private void OnItemEnded()
    {
        if (_activeItem is Track { Data: { } data } track && !DriveMonitorService.IsReachable(data.Location))
        {
            // the engine stopped because its file is gone, not because the item was played to the end (the monitor may not know about the drive yet)
            OnPlaybackLost(track, data.Location);
        }
        else
        {
            _timer.Stop();
            Position = 0d;
            BufferedSeconds = 0d;
            StreamBitRate = 0;
            
            // live streams have no duration (end): an idle engine there is a dropped connection, not a finished item
            if (_activeItem != null && _activeItem.Duration > 0d)
            {
                // the queue decides: next item (ActiveItemChanged keeps playback going), repeat, or QueueEnded
                WeakReferenceMessenger.Default.Send(new Messages.ItemEnded(_activeItem));
            }
            
            // nobody restarted playback
            if (_player?.State is not (PlaybackState.Playing or PlaybackState.Paused))
            {
                Playing = false;
            }
        }
    }
    
    private void OnDrivesChanged(IReadOnlyList<string> mounts)
    {
        // the monitor calls from its own thread: the player is used on the UI thread
        Dispatcher.UIThread.Post(() =>
        {
            // a drive was connected or disconnected: if the file that plays is on it, check whether the file can still be read
            if (_player?.State == PlaybackState.Playing 
                && _activeItem is Track { Data: { } data } track 
                && DriveMonitorService.IsOn(data.Location, mounts))
            {
                _ = ConfirmLossAsync(track, data.Location);
            }
        });
    }
    
    /// <summary>
    /// Tells whether the position of the playing file has not changed for 2 seconds: its drive may have been pulled out, or the engine stopped for another reason
    /// </summary>
    private bool IsStalled(IPlayer player)
    {
        if (player.State == PlaybackState.Playing)
        {
            var position = player.Position;
            if (Math.Abs(position - _tickPosition) > 0.001d)
            {
                _tickPosition = position;
                _stalledTicks = 0;
            }
            else
            {
                _stalledTicks++;
            }
        }
        else
        {
            _tickPosition = -1d;
            _stalledTicks = 0;
        }
        return _stalledTicks >= StallTicks;
    }
    
    /// <summary>
    /// Checks whether the playing file can still be read. If not, the playback is lost: it is stopped, logged and the user is told. 
    /// If it can be read but the output device has stopped asking for sound, the device is gone: the playback is stopped and logged.
    /// Otherwise nothing changes: the stall has another cause
    /// </summary>
    private async Task ConfirmLossAsync(Track track, string location)
    {
        if (!_checkingLoss)
        {
            _checkingLoss = true;
            _timer.Stop(); // no ticks while the file is checked
            Log.Write(LogType.INFO, $"[PlayerService] Playback stalled, checking if the file can be read: '{location}'");
            
            // a drive that does not answer in time counts as lost
            var check = Task.Run(() => DriveMonitorService.IsReachable(location));
            var answered = await Task.WhenAny(check, Task.Delay(LossCheckTimeout)) == check;
            var lost = !answered || !await check;
            
            // the user may have stopped, paused or changed the item meanwhile
            if (ReferenceEquals(_activeItem, track) && _player?.State == PlaybackState.Playing)
            {
                if (lost)
                {
                    OnPlaybackLost(track, location);
                }
                else
                {
                    if (_player is SoundFlowPlayer { IsOutputLost: true } local)
                    {
                        OnOutputLost(local);
                    }
                    else
                    {
                        _stalledTicks = 0;
                        _timer.Start();
                    }
                }
            }
            
            _checkingLoss = false;
        }
    }
    
    /// <summary>
    /// The output device stopped asking for sound (unplugged, switched off): playback is stopped and the device let go, 
    /// so that the next Play opens the device that is there then, or plays in silence when it is not
    /// </summary>
    private void OnOutputLost(SoundFlowPlayer player)
    {
        Log.Write(LogType.ERROR, "[PlayerService] Playback stopped, the output device is gone");
        Stop();
        player.ReleaseOutput();
    }
    
    private void OnPlaybackLost(Track track, string location)
    {
        Log.Write(LogType.ERROR, $"[PlayerService] Playback lost, the file can not be read (its drive may be disconnected): '{location}'");
        Stop();
        PlaybackLost?.Invoke(track);
    }
    
    /// <summary>
    /// The item was handed to the player by the user or the queue (not a technical restart)
    /// </summary>
    private static void UpdatePlayedAt(IMediaItem item)
    {
        if (item is Track track)
        {
            TrackManagerService.SetLastPlayed(track);
            WeakReferenceMessenger.Default.Send(new Messages.QueueRequest(track, TableAction.UpdateItem));
        }
    }
    
    private void SetVolume()
    {
        foreach (var player in _players.Values)
        {
            player.SetVolume(Volume);
        }
    }
    
    private static NavigationTarget? GetPlayerKey(IMediaItem item) => item switch
    {
        Track => NavigationTarget.LocalComputer,
        RadioStation => NavigationTarget.OnlineRadio,
        _ => null
    };
    
    private bool IsActiveTrack(Track track)
    {
        // item is not null, is Track type, and equals by path
        return _activeItem is Track && string.Equals(_activeItem.Location, track.Data?.Location, SCM);
    }
}
