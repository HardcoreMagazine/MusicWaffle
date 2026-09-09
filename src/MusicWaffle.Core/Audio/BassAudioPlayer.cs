using System.Runtime.InteropServices;
using ManagedBass;
using ManagedBass.Fx;

namespace MusicWaffle.Core.Audio;

public sealed class BassAudioPlayer : IDisposable
{
    public PlaybackState State { get; private set; } = PlaybackState.Stopped;
    
    public double Volume
    {
        get => _playbackStream != 0 ? Bass.ChannelGetAttribute(_playbackStream, ChannelAttribute.Volume) : 1.0;
        set
        {
            if (_playbackStream != 0)
            {
                Bass.ChannelSetAttribute(_playbackStream, ChannelAttribute.Volume, Math.Clamp(value, 0.0, 1.0));
            }
        }
    }
    
    public double PlaybackSpeed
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
    }

    private long Position
    {
        get
        {
            if (_playbackStream == 0)
            {
                return 0;
            }
            else
            {
                var bytes = Bass.ChannelGetPosition(_playbackStream);
                return (long)Bass.ChannelBytes2Seconds(_playbackStream, bytes);
            }
        }
        set
        {
            if (_playbackStream != 0)
            {
                var bytes = Bass.ChannelSeconds2Bytes(_playbackStream, value);
                Bass.ChannelSetPosition(_playbackStream, bytes);
            }
        }
    }

    private long Duration
    {
        get
        {
            if (_playbackStream == 0)
            {
                return 0;
            }
            else
            {
                var bytes = Bass.ChannelGetLength(_playbackStream);
                return (long)Bass.ChannelBytes2Seconds(_playbackStream, bytes);
            }
        }
    }

    private int _decodeStream;
    
    private int _playbackStream;
    
    private int _flacPluginHandle;
    
    private bool _isDisposed = false;
    
    public BassAudioPlayer()
    {
        // device="-1" -- OS default playback device; TODO add device customization
        if (!Bass.Init(-1, 44100, DeviceInitFlags.Default, IntPtr.Zero))
        {
            // throw new InvalidOperationException($"Failed to initialize BASS engine. Error: {Bass.LastError}");
        }

        LoadPlugin("libbassflac.so", "bassflac.dll"); // FLAC support
    }

    public void SetPosition(double newPosition)
    {
        if (_playbackStream != 0)
        {
            var durationInSeconds = Bass.ChannelBytes2Seconds(_playbackStream, Bass.ChannelGetLength(_playbackStream));
            var clampedPosition = Math.Clamp(newPosition, 0d, durationInSeconds);

            var targetBytePosition = Bass.ChannelSeconds2Bytes(_playbackStream, clampedPosition);

            Bass.ChannelSetPosition(_playbackStream, targetBytePosition);
        }
    }
    
    public void Play(string filePath)
    {
        if (File.Exists(filePath))
        {
            _decodeStream = Bass.CreateStream(filePath, 0, 0, BassFlags.Decode | BassFlags.Float);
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

            Bass.ChannelPlay(_playbackStream);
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
            Bass.ChannelPlay(_playbackStream);
            State = PlaybackState.Playing;
        }
    }

    public void Stop()
    {
        if (_playbackStream != 0)
        {
            Bass.StreamFree(_playbackStream);
            _playbackStream = 0;
            _decodeStream = 0;
        }

        State = PlaybackState.Stopped;
    }
    
    public void Dispose() // BASS is written in C and counts as "unmanaged resource"
    {
        if (!_isDisposed)
        {
            Stop();

            if (_flacPluginHandle != 0)
            {
                Bass.PluginFree(_flacPluginHandle);
            }

            Bass.Free();
            GC.SuppressFinalize(this);
        }
    }
    
    private void LoadPlugin(string nameWindows, string nameLinux)
    {
        var libraryName = RuntimeInformation.IsOSPlatform(OSPlatform.Linux)
            ? nameLinux 
            : nameWindows;

        _flacPluginHandle = Bass.PluginLoad(libraryName);
    }
}