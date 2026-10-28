using System;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Messaging;
using MusicWaffle.Core.Audio.Models;
using MusicWaffle.Core.Audio.Players;
using MusicWaffle.Desktop.Models.UI;

namespace MusicWaffle.Desktop.Services;

internal sealed partial class PlayerService : ObservableObject, IDisposable 
{
    //TODO: high: hold all player instances instead of just 1 actively required for _activeItem playback
    [ObservableProperty] private bool _playing = false;
    [ObservableProperty] private double _position = 0d;
    [ObservableProperty] private double _volume = 50d;
    [ObservableProperty] private bool _muted = false;

    private IPlayer? _player;
    private IMediaItem? _activeItem;
    private NavigationTarget? _playerTarget;
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(250) };
    private double _lastVolume = 50d;
    
    public PlayerService()
    {
        _timer.Tick += (_, _) => Position = _player?.Position ?? 0d;
        WeakReferenceMessenger.Default.RegisterAll(this);
    }

    partial void OnPlayingChanged(bool value)
    {
        if (value) // true -> play|resume
        {
            if (_player != null && _activeItem != null)
            {
                _timer.Start();
                if (_player.State == PlaybackState.Paused)
                {
                    _player.Resume();
                }
                else
                {
                    _player.Play(_activeItem);
                }
            }
            else
            {
                // item is null or player is missing (???) -> push update on UI thread
                Dispatcher.UIThread.Post(() => Playing = false);
            }
        }
        else // false -> pause|stop
        {
            _timer.Stop();
            if (_player?.State == PlaybackState.Playing && _activeItem != null)
            {
                _player?.Pause();
            }
            else
            {
                _player?.Stop();
            }
        }
    }

    partial void OnVolumeChanged(double value)
    {
        _player?.SetVolume(value);
    }

    partial void OnMutedChanged(bool value)
    {
        if (value) // true -> mute
        {
            _lastVolume = Volume;
            Volume = 0d; // will trigger OnVolumeChanged, and in turn will set player's volume
        }
        else // false -> unmute
        {
            Volume = _lastVolume;
        }
    }

    partial void OnPositionChanged(double value)
    {
        if (_activeItem != null)
        {
            if (value >= _activeItem.Duration)
            {
                _timer.Stop();
                _player?.Stop();
                Dispatcher.UIThread.Post(() =>
                {
                    // WeakReferenceMessenger.Default.Send();
                    Position = 0d;
                });
            }
            else
            {
                _player?.Position = value;
            }
        }
    }
    
    public void Dispose()
    {
        _timer.Stop();
        ReleasePlayer();
    }
    
    public void SetActiveItem(IMediaItem? item, NavigationTarget target)
    {
        _player?.Stop();
        Position = 0d;
        _activeItem = item;
        SetPlayer(target);
    }
    
    public void Seek(double seconds)
    {
        if (_player != null && _activeItem != null)
        {
            Position = seconds;
        }
    }
    
    private static NavigationTarget? GetCompatible(NavigationTarget target)
    {
        switch (target)
        {
            case NavigationTarget.Music:
            case NavigationTarget.PlaybackHistory:
            case NavigationTarget.RecentlyAdded:
            case NavigationTarget.RecentlyModified:
            case NavigationTarget.MostPlayed:
            case NavigationTarget.LocalComputer:
                return NavigationTarget.LocalComputer;
            case NavigationTarget.OnlineRadio:
                return NavigationTarget.OnlineRadio;
            // case NavigationTarget.PlaylistExplorer:
            // case NavigationTarget.Audiobooks:
            // case NavigationTarget.Podcasts:
            // case NavigationTarget.SoundCloudSearch:
            // case NavigationTarget.SpotifySearch:
            default:
                return null;
        }
    }
    
    private void SetPlayer(NavigationTarget target)
    {
        var compatiblePlayer = GetCompatible(target);
        if (compatiblePlayer != null && compatiblePlayer != _playerTarget)
        {
            ReleasePlayer();
            
            _playerTarget = compatiblePlayer;
            _player = compatiblePlayer switch
            {
                NavigationTarget.LocalComputer => new BassPlayer(0),
                // NavigationTarget.OnlineRadio => new RadioPlayer(),
                _ => null
            };
        }
    }
    
    private void ReleasePlayer()
    {
        if (_player != null)
        {
            Playing = false;
            _player.Stop();
            (_player as IDisposable)?.Dispose();
            _player = null;
            _playerTarget = null;
        }
    }
}