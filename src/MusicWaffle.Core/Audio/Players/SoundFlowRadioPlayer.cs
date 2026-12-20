using MusicWaffle.Core.Audio.Models.Clips;
using MusicWaffle.Core.Audio.Models.Playback;
using MusicWaffle.Core.Audio.Output;
using MusicWaffle.Core.Audio.Radio;

namespace MusicWaffle.Core.Audio.Players;

/// <summary>
/// Plays online radio stations on the output device of AudioHost. The last minutes of the station are kept in memory,
/// so the player can be paused (the station keeps being read) and can move back and forth within the held part, up to the live edge
/// </summary>
public sealed class SoundFlowRadioPlayer : IPlayer, IDisposable
{
    // raised on a stream thread; the owner moves it to the UI thread
    public event Action<string?>? NowPlayingChanged;
    public event Action<string?>? StationNameChanged;
    
    public const int MinBufferMinutes = 1;
    public const int MaxBufferMinutes = 120;
    public const int DefaultBufferMinutes = 5;
    
    /// <summary>
    /// Connecting and buffering count as "playing" too, so that "not yet" is not mistaken for "stopped" by the owner
    /// </summary>
    public PlaybackState State => _session switch
    {
        { IsActive: true, IsPaused: true } => PlaybackState.Paused,
        { IsActive: true } => PlaybackState.Playing,
        _ => PlaybackState.Stopped
    };
    
    public double Duration => 0d; // a live stream has no duration
    
    /// <summary>
    /// How many seconds of the station are held now (never more than the buffer minutes). The Position runs from minus this value up to 0
    /// </summary>
    public double BufferedSeconds => _session?.BufferedSeconds ?? 0d;
    
    /// <summary>
    /// The bitrate of the station in kilobits per second, measured from the bytes that arrive. 0 until it is known, which takes a few seconds
    /// </summary>
    public int BitRate => _session?.BitRate ?? 0;
    
    /// <summary>
    /// 0 at the live edge, below 0 for the seconds the sound is behind it. Setting it moves the sound there (0 or above means the live edge)
    /// </summary>
    public double Position
    {
        get => _session?.Position ?? 0d;
        set => _session?.Seek(value);
    }
    
    /// <summary>
    /// The minimum number of minutes of the station to hold. It applies to the station played next and is kept between the limits
    /// </summary>
    public int BufferMinutes { get; set; } = DefaultBufferMinutes;
    
    private readonly object _lock = new();
    private volatile RadioSession? _session;
    
    public void Play(IMediaItem item)
    {
        Stop(); // one station at a time; also ends a connection still in flight
        
        var session = new RadioSession(item.Location, TimeSpan.FromMinutes(Math.Clamp(BufferMinutes, MinBufferMinutes, MaxBufferMinutes)));
        
        // titles that an old session reports late are ignored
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
    /// Blocking: call it from a background thread. Writes the last seconds of the station that are held (all of them, if fewer are held) as an MP3 stream.
    /// Returns the length and the bitrate (kilobits per second) of what was written. Throws when no station is playing or nothing is held yet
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