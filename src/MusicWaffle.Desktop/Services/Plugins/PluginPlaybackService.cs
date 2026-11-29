using System;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Messaging;
using MusicWaffle.Desktop.Models.Messages;
using MusicWaffle.Desktop.Models.Player;
using MusicWaffle.Plugins;
using MusicWaffle.Plugins.Models;
using MusicWaffle.Plugins.Services;
using PlaybackState = MusicWaffle.Plugins.Models.PlaybackState;

namespace MusicWaffle.Desktop.Services.Plugins;

/// <summary>
/// The player for one plugin
/// </summary>
internal sealed class PluginPlaybackService : IPluginPlayback
{
    public MediaItemInfo? ActiveItem
    {
        get
        {
            _permissions.Require(PluginPermission.PlaybackRead);
            return PluginMapper.ToMediaItemInfo(_host.Events.ActiveItem);
        }
    }
    
    public TrackInfo? ActiveTrack
    {
        get
        {
            _permissions.Require(PluginPermission.PlaybackRead);
            return PluginMapper.ToTrackInfo(_host.Events.ActiveItem as Track);
        }
    }
    
    public PlaybackState State
    {
        get
        {
            _permissions.Require(PluginPermission.PlaybackRead);
            return _host.Events.GetState();
        }
    }
    
    public double Position
    {
        get
        {
            _permissions.Require(PluginPermission.PlaybackRead);
            return _host.Player.Position;
        }
    }
    
    public double Volume
    {
        get
        {
            _permissions.Require(PluginPermission.PlaybackRead);
            
            // a muted player holds 0, the volume it comes back to is the last one
            return _host.Player.Muted ? _host.Player.LastVolume : _host.Player.Volume;
        }
    }
    
    public bool IsMuted
    {
        get
        {
            _permissions.Require(PluginPermission.PlaybackRead);
            return _host.Player.Muted;
        }
    }
    
    private readonly PluginHost _host;
    private readonly PluginPermissions _permissions;
    
    public PluginPlaybackService(PluginHost host, PluginPermissions permissions)
    {
        _host = host;
        _permissions = permissions;
    }
    
    public Task PlayAsync()
    {
        return ControlAsync(() => WeakReferenceMessenger.Default.Send(new Messages.PlayRequested()));
    }
    
    public Task PauseAsync()
    {
        return ControlAsync(() => WeakReferenceMessenger.Default.Send(new Messages.PauseRequested()));
    }
    
    public Task StopAsync()
    {
        return ControlAsync(() => WeakReferenceMessenger.Default.Send(new Messages.StopRequested()));
    }
    
    public Task SeekAsync(double seconds)
    {
        return ControlAsync(() => _host.Player.Seek(seconds));
    }
    
    public Task SetVolumeAsync(double volume)
    {
        return ControlAsync(() =>
        {
            if (_host.Player.Muted)
            {
                _host.Player.Muted = false; // a change of the volume ends the mute, as it does for the user
            }
            _host.Player.Volume = Math.Clamp(volume, 0d, 100d);
        });
    }
    
    public Task SetMutedAsync(bool muted)
    {
        return ControlAsync(() => _host.Player.Muted = muted);
    }
    
    public Task PreviousAsync()
    {
        return ControlAsync(() => _host.Queue.PreviousItemCommand.Execute(null));
    }
    
    public Task NextAsync()
    {
        return ControlAsync(() => _host.Queue.NextItemCommand.Execute(null));
    }
    
    private Task ControlAsync(Action action)
    {
        _permissions.Require(PluginPermission.PlaybackControl);
        
        // the player and the queue are bound to the views: they are touched on the UI thread
        return PluginUIThread.RunAsync(action);
    }
}
