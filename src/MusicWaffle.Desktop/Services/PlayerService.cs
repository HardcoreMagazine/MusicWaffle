using System;
using CommunityToolkit.Mvvm.Messaging;
using MusicWaffle.Core.Audio.Models;
using MusicWaffle.Core.Audio.Players;
using MusicWaffle.Desktop.Models.UI;

namespace MusicWaffle.Desktop.Services;

internal sealed class PlayerService : IDisposable
{
    private IPlayer? _player;
    private NavigationTarget? _playerTarget;
    
    public PlayerService()
    {
        WeakReferenceMessenger.Default.RegisterAll(this);//TODO
    }
    
    public void Play(IMediaItem item, NavigationTarget source)
    {
        // if player doesn't exist OR caller is not compatible with current player
        if (_player == null || _playerTarget != GetCompatible(source))
        {
            GetPlayer(source);
        }
        _player?.Play(item);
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
            // case NavigationTarget.Podcasts:
            // case NavigationTarget.Audiobooks:
            // case NavigationTarget.OnlineRadio:
            // case NavigationTarget.PlaylistExplorer:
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
                _ => null
            };
        }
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
    
    public void Dispose()
    {
        ReleasePlayer();
    }
}