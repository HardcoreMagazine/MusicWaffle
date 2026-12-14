using MusicWaffle.Core.Audio.Models;
using MusicWaffle.Core.Audio.Output;
using MusicWaffle.Core.Audio.Radio;

namespace MusicWaffle.Core.Audio.Players;

/// <summary>
/// Plays online radio stations on the output device of AudioHost
/// </summary>
public sealed class SoundFlowRadioPlayer : IPlayer, IDisposable
{
    // raised on a thread of the stream: the owner moves it to the UI thread
    public event Action<string?>? NowPlayingChanged;
    public event Action<string?>? StationNameChanged;
    
    /// <summary>
    /// Connecting and buffering are "playing" too: "not yet" must not look like "stopped" to the owner
    /// </summary>
    public PlaybackState State => _session is { IsActive: true } 
        ? PlaybackState.Playing 
        : PlaybackState.Stopped;
    
    public double Duration => 0d; // livestream has no duration
    
    public double Position
    {
        get => 0d;
        set { } // temporarily empty, in the future "seek" MAY be added
    }
    
    private readonly object _lock = new();
    private volatile RadioSession? _session;
    
    public void Play(IMediaItem item)
    {
        Stop(); // one station at a time; also ends a connection still in flight
        
        var session = new RadioSession(item.Location);
        
        // what an old session says late is not of interest
        session.NowPlayingChanged += value =>
        {
            if (ReferenceEquals(_session, session))
            {
                NowPlayingChanged?.Invoke(value);
            }
        };
        session.StationNameChanged += value =>
        {
            if (ReferenceEquals(_session, session))
            {
                StationNameChanged?.Invoke(value);
            }
        };
        
        lock (_lock)
        {
            _session = session;
        }
        session.Start();
    }
    
    public void Pause() => Stop(); // live: no buffer to pause into (yet)
    
    public void Resume() { }
    
    public void Stop()
    {
        RadioSession? session;
        lock (_lock)
        {
            session = _session;
            _session = null;
        }
        
        if (session != null)
        {
            session.Cancel();
            
            // live data belongs to the stream that is gone
            if (session.NowPlaying != null)
            {
                NowPlayingChanged?.Invoke(null);
            }
            if (session.StationName != null)
            {
                StationNameChanged?.Invoke(null);
            }
        }
    }
    
    public void SetVolume(double value)
    {
        AudioHost.Volume = (float)(Math.Clamp(value, 0d, 100d) / 100d);
        _session?.ApplyVolume();
    }
    
    public void Dispose()
    {
        Stop();
    }
}