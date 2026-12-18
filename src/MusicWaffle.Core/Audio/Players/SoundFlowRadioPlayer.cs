using MusicWaffle.Core.Audio.Models.Clips;
using MusicWaffle.Core.Audio.Models.Playback;
using MusicWaffle.Core.Audio.Output;
using MusicWaffle.Core.Audio.Radio;

namespace MusicWaffle.Core.Audio.Players;

/// <summary>
/// Plays online radio stations on the output device of AudioHost. The last minutes of the station are kept in memory:
/// the player can be paused (the station goes on to be read) and moved back, up to the live edge
/// </summary>
public sealed class SoundFlowRadioPlayer : IPlayer, IDisposable
{
    // raised on a thread of the stream: the owner moves it to the UI thread
    public event Action<string?>? NowPlayingChanged;
    public event Action<string?>? StationNameChanged;
    
    public const int MinBufferMinutes = 1;
    public const int MaxBufferMinutes = 120;
    public const int DefaultBufferMinutes = 5;
    
    /// <summary>
    /// Connecting and buffering are "playing" too: "not yet" must not look like "stopped" to the owner
    /// </summary>
    public PlaybackState State => _session switch
    {
        { IsActive: true, IsPaused: true } => PlaybackState.Paused,
        { IsActive: true } => PlaybackState.Playing,
        _ => PlaybackState.Stopped
    };
    
    public double Duration => 0d; // livestream has no duration
    
    /// <summary>
    /// How much of the station is held now, in seconds (never more than the buffer minutes): the Position goes from minus this up to 0
    /// </summary>
    public double BufferedSeconds => _session?.BufferedSeconds ?? 0d;
    
    /// <summary>
    /// 0 at the live edge, below 0 for the seconds that the sound is behind it. Set: moves the sound there (0 or above is the live edge)
    /// </summary>
    public double Position
    {
        get => _session?.Position ?? 0d;
        set => _session?.Seek(value);
    }
    
    /// <summary>
    /// How much of the station is held at least (applies to the station that is played next). Kept between the limits
    /// </summary>
    public int BufferMinutes { get; set; } = DefaultBufferMinutes;
    
    private readonly object _lock = new();
    private volatile RadioSession? _session;
    
    public void Play(IMediaItem item)
    {
        Stop(); // one station at a time; also ends a connection still in flight
        
        var session = new RadioSession(item.Location, TimeSpan.FromMinutes(Math.Clamp(BufferMinutes, MinBufferMinutes, MaxBufferMinutes)));
        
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
    
    /// <summary>
    /// Blocking, call from a background thread. Writes the last seconds of the station that are held (all of them, when there are less) as an MP3 stream.
    /// Gives the length and the bitrate (kilobits per second) of what was written. Throws when no station is played or nothing of it is held yet
    /// </summary>
    public RadioClipResult WriteClip(double seconds, Stream destination, IProgress<double>? progress, CancellationToken token)
    {
        var session = _session ?? throw new InvalidOperationException("No station is playing");
        return session.WriteClip(seconds, destination, progress, token);
    }
    
    public void Pause() => _session?.Pause();
    
    public void Resume() => _session?.Resume();
    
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