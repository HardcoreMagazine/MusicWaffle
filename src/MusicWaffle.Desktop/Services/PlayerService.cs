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
    //TODO: hold all player instances instead of just 1 actively required for _activeItem playback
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
        if (_activeItem != null && value >= _activeItem.Duration)
        {
            // playback finished:
            _timer.Stop();
            PlaybackEnded();
        }
    }
    
    public void Dispose()
    {
        _timer.Stop();
        ReleasePlayer();
    }
    
    public void SetActiveItem(IMediaItem? item)
    {
        _activeItem = item;
    }
    
    public void TogglePlayPause()
    {
        if (_player != null)
        {
            switch (_player.State)
            {
                case PlaybackState.Playing:
                    _timer.Stop();
                    _player.Pause();
                    break;
                case PlaybackState.Paused:
                    _timer.Start();
                    _player.Resume();
                    break;
                case PlaybackState.Stopped:
                default:
                    if (_activeItem != null)
                    {
                        _timer.Start();
                        _player.Play(_activeItem);
                    }
                    break;
            }
        }
    }
    
    public void Seek(double seconds)
    {
        if (_player != null)
        {
            Position = seconds;
            _player.Position = seconds;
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
    
    private void GetPlayer(NavigationTarget target)
    {
        ReleasePlayer();
        var compatiblePlayer = GetCompatible(target);
        if (compatiblePlayer != null)
        {
            _playerTarget = compatiblePlayer;
            _player = compatiblePlayer switch
            {
                NavigationTarget.LocalComputer => new BassPlayer(0),
                // NavigationTarget.OnlineRadio => new RadioPlayer(),
                _ => null
            };
        }
    }
    
    private void PlaybackEnded()
    {
        _timer.Stop();
        Dispatcher.UIThread.Post(() =>
        {
            if (_activeItem != null)
            {
                // WeakReferenceMessenger.Default.Send();
            }
        });
    }
    
    private void ReleasePlayer()
    {
        if (_player != null)
        {
            _player.Stop();
            (_player as IDisposable)?.Dispose();
            _player = null;
            _playerTarget = null;
        }
    }
}