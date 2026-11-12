using ManagedBass;
using ManagedBass.Fx;
using MusicWaffle.Core.Audio.Models;
using MusicWaffle.Core.Diagnostics;
using PlaybackState = MusicWaffle.Core.Audio.Models.PlaybackState;

namespace MusicWaffle.Core.Audio.Players;

public sealed class BassPlayer : IPlayer, IDisposable
{
    public PlaybackState State { get; private set; } = PlaybackState.Stopped; 
    /*public double PlaybackSpeed
    {
        get
        {
            if (_playbackStream == 0)
            {
                return 1.0d;
            }
            else
            {
                var tempo = Bass.ChannelGetAttribute(_playbackStream, ChannelAttribute.Tempo);
                return (tempo / 100.0d) + 1.0d;
            }
        }
        set
        {
            if (_playbackStream != 0)
            {
                // Percentage change: -50% = 0.5x, 0% = 1.0x, 100% = 2.0x
                var percentage = (Math.Max(0.1, value) - 1.0) * 100.0;
                Bass.ChannelSetAttribute(_playbackStream, ChannelAttribute.Tempo, percentage);
            }
        }
    }*/ //TODO: low: playback speed setting [part of 'equalizer' feature]
    public double Duration
    {
        get
        {
            if (_playbackStream == 0)
            {
                return 0d;
            }
            else
            {
                var bytes = Bass.ChannelGetLength(_playbackStream);
                return Bass.ChannelBytes2Seconds(_playbackStream, bytes);
            }
        }
    }
    public double Position
    {
        get
        {
            if (_playbackStream == 0)
            {
                return _lastPosition;
            }
            else
            {
                var bytes = Bass.ChannelGetPosition(_playbackStream);
                return Bass.ChannelBytes2Seconds(_playbackStream, bytes);
            }
        }
        set
        {
            _lastPosition = value;
            if (_playbackStream != 0)
            {
                var totalBytes = Bass.ChannelGetLength(_playbackStream);
                var durationInSeconds = Bass.ChannelBytes2Seconds(_playbackStream, totalBytes);
                var clamped = Math.Clamp(_lastPosition, 0d, durationInSeconds);

                var targetBytes = Bass.ChannelSeconds2Bytes(_playbackStream, clamped);
                Bass.ChannelSetPosition(_playbackStream, targetBytes);
            }
        }
    }
    
    private static readonly Dictionary<string, int> PluginHandsles = [];
    private double _lastPosition = 0d;
    private int _decodeStream;
    private int _playbackStream;
    private bool _isDisposed = false;
    
    //TODO: med: object reinitialization on device change - instead of full app restart
    // done???
    public BassPlayer(int playbackDeviceIndex)
    {
        if (!Bass.Init(playbackDeviceIndex, 44100, DeviceInitFlags.Default, IntPtr.Zero))
        {
            Log.Write(LogType.CRIT, $"[BassAudioPlayer] Failed to initialize BASS engine: '{Bass.LastError}'");
        }
        
        // plugins for reading (decoding) files:
        LoadPlugin("libbassflac.so", "bassflac.dll"); // FLAC support
        LoadPlugin("libbassopus.so", "bassopus.dll"); // OPUS support
    }
    
    public void SetVolume(double value) 
        // BASS wrapper uses 2-point precision, but instead of double/float it uses INT32,
        // so "full" volume is 100 * 100 = 10_000
        => Bass.GlobalStreamVolume = (int)(Math.Clamp(value, 0d, 100d) * 100);
    
    public void Play(IMediaItem track)
    {
        if (File.Exists(track.Location))
        {
            // can't have 2+ tracks playing at the same time
            Stop();
            
            _decodeStream = Bass.CreateStream(track.Location, 0, 0, BassFlags.Decode | BassFlags.Float);
            if (_decodeStream == 0)
            {
                return;
            }
            
            _playbackStream = BassFx.TempoCreate(_decodeStream, BassFlags.FxFreeSource | BassFlags.Float);
            if (_playbackStream == 0)
            {
                Bass.StreamFree(_decodeStream);
                _decodeStream = 0;
                return;
            }
            
            // use _lastPosition if USER updated position before hitting "play"
            if (_lastPosition > 0d)
            {
                var totalBytes = Bass.ChannelGetLength(_playbackStream);
                var durationInSeconds = Bass.ChannelBytes2Seconds(_playbackStream, totalBytes);
                var clamped = Math.Clamp(_lastPosition, 0d, durationInSeconds);
                
                var targetBytes = Bass.ChannelSeconds2Bytes(_playbackStream, clamped);
                Bass.ChannelSetPosition(_playbackStream, targetBytes);
            }
            
            // ensure playback is NOT restarted (!! _lastPosition)
            Bass.ChannelPlay(_playbackStream, Restart: false);
            
            State = PlaybackState.Playing;
        }
    }
    
    public void Pause()
    {
        if (State == PlaybackState.Playing && _playbackStream != 0)
        {
            Bass.ChannelPause(_playbackStream);
            State = PlaybackState.Paused;
        }
    }
    
    public void Resume()
    {
        if (State == PlaybackState.Paused && _playbackStream != 0)
        {
            Bass.ChannelPlay(_playbackStream, Restart: false);
            
            State = PlaybackState.Playing;
        }
    }
    
    public void Restart()
    {
        if (_playbackStream != 0 && State != PlaybackState.Stopped)
        {
            Bass.ChannelPlay(_playbackStream, Restart: true);
        }
    }
    
    public void Stop()
    {
        if (_playbackStream != 0)
        {
            Bass.ChannelStop(_playbackStream);
            Bass.StreamFree(_playbackStream);
            _playbackStream = 0;
            _decodeStream = 0;
        }
        
        if (State is PlaybackState.Playing or PlaybackState.Paused)
        {
            _lastPosition = 0d;
        }
        
        State = PlaybackState.Stopped;
    }
    
    private void LoadPlugin(string nameLinux, string nameWindows)
    {
        var runtimeId = OperatingSystem.IsLinux() ? "linux-x64" : "win-x64";
        var targetLib = OperatingSystem.IsLinux() ? nameLinux : nameWindows;
        var fullPath = Path.Combine(AppContext.BaseDirectory, "runtimes", runtimeId, "native", targetLib);        
        var pluginHandle = Bass.PluginLoad(fullPath);
        if (pluginHandle == 0)
        {
            Log.Write(LogType.CRIT, $"[BassAudioPlayer] Failed to initialize plugin '{targetLib}': '{Bass.LastError}'");
        }
        else
        {
            PluginHandsles.Add(targetLib, pluginHandle);
        }
    }
    
    public void Dispose() // BASS is written in C and counts as "unmanaged resource"
    {
        if (!_isDisposed)
        {
            Stop();
            
            foreach (var plugin in PluginHandsles.Where(plugin => plugin.Value != 0))
            {
                Bass.PluginFree(plugin.Value);
            }
            
            Bass.Free();
            GC.SuppressFinalize(this);
            
            _isDisposed = true;
        }
    }
}