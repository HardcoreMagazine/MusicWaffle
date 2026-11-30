using ManagedBass;
using ManagedBass.Fx;
using MusicWaffle.Core.Audio.Effects;
using MusicWaffle.Core.Audio.Models;
using MusicWaffle.Core.Diagnostics;
using PlaybackState = MusicWaffle.Core.Audio.Models.PlaybackState;

namespace MusicWaffle.Core.Audio.Players;

public sealed class BassPlayer : IPlayer, IDisposable
{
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
    
    public PlaybackState State { get; private set; } = PlaybackState.Stopped; 
    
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
    private int _equalizerFx;
    private int _preampFx;
    private AudioEffects _effects = new();
    private bool _isDisposed = false;
    
    public BassPlayer(int playbackDeviceIndex)
    {
        if (!Bass.Init(playbackDeviceIndex, 44100, DeviceInitFlags.Default, IntPtr.Zero))
        {
            Log.Write(LogType.CRIT, $"[BassPlayer] Failed to initialize BASS engine: '{Bass.LastError}'");
        }
        
        // plugins for reading (decoding) files:
        LoadPlugin("libbassflac.so", "bassflac.dll"); // FLAC support
        LoadPlugin("libbassopus.so", "bassopus.dll"); // OPUS support
        LoadPlugin("libbass_aac.so", "bass_aac.dll"); // AAC support (.m4a, .mp4, .aac)
        LoadPlugin("libbassalac.so", "bassalac.dll"); // ALAC support (.m4a)
        LoadPlugin("libbassape.so", "bassape.dll"); // APE support
        LoadPlugin("libbasswebm.so", "basswebm.dll"); // MKA/WebM support
    }
    
    public void SetVolume(double value) 
        // BASS wrapper uses 2-point precision, but instead of double/float it uses INT32,
        // so "full" volume is 100 * 100 = 10_000
        => Bass.GlobalStreamVolume = (int)(Math.Clamp(value, 0d, 100d) * 100);
    
    /// <summary>
    /// Equalizer, balance and speed: applied to the playing track at once and to every track started later.
    /// The object is kept, not copied: call again after changing it
    /// </summary>
    public void SetEffects(AudioEffects effects)
    {
        _effects = effects;
        ApplyEffects();
    }
    
    public void Play(IMediaItem track)
    {
        if (File.Exists(track.Location))
        {
            // can't have 2+ tracks playing at the same time
            Stop();
            
            _decodeStream = Bass.CreateStream(track.Location, 0, 0, BassFlags.Decode | BassFlags.Float);
            if (_decodeStream == 0)
            {
                Log.Write(LogType.ERROR, $"[BassPlayer] Failed to open '{track.Location}': '{Bass.LastError}'");
                return;
            }
            
            _playbackStream = BassFx.TempoCreate(_decodeStream, BassFlags.FxFreeSource | BassFlags.Float);
            if (_playbackStream == 0)
            {
                Log.Write(LogType.ERROR, $"[BassPlayer] Failed to create the tempo stream for '{track.Location}': '{Bass.LastError}'");
                Bass.StreamFree(_decodeStream);
                _decodeStream = 0;
                return;
            }
            
            CreateEffects();
            ApplyEffects();
            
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
            Bass.StreamFree(_playbackStream); // frees its effects too
            _playbackStream = 0;
            _decodeStream = 0;
            _equalizerFx = 0;
            _preampFx = 0;
        }
        
        if (State is PlaybackState.Playing or PlaybackState.Paused)
        {
            _lastPosition = 0d;
        }
        
        State = PlaybackState.Stopped;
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
            PluginHandsles.Clear();
            
            Bass.Free();
            GC.SuppressFinalize(this);
            
            _isDisposed = true;
        }
    }
    
    /// <summary>
    /// Effects live on the stream: every new stream gets its own. A disabled equalizer stays in place with neutral values
    /// </summary>
    private void CreateEffects()
    {
        // higher priority runs first: preamp, then the bands
        _preampFx = Bass.ChannelSetFX(_playbackStream, EffectType.VolumeBfx, 1);
        if (_preampFx == 0)
        {
            Log.Write(LogType.ERROR, $"[BassPlayer] Failed to create the preamp: '{Bass.LastError}'");
        }
        
        _equalizerFx = Bass.ChannelSetFX(_playbackStream, EffectType.PeakEQ, 0);
        if (_equalizerFx == 0)
        {
            Log.Write(LogType.ERROR, $"[BassPlayer] Failed to create the equalizer: '{Bass.LastError}'");
        }
    }
    
    private void ApplyEffects()
    {
        if (_playbackStream != 0)
        {
            // tempo is a percentage change: -80 = 0.2x, 0 = 1.0x, 200 = 3.0x
            var speed = Math.Clamp(_effects.Speed, AudioEffects.MinSpeed, AudioEffects.MaxSpeed);
            Bass.ChannelSetAttribute(_playbackStream, ChannelAttribute.Tempo, (speed - 1d) * 100d);
            Bass.ChannelSetAttribute(_playbackStream, ChannelAttribute.Pan, Math.Clamp(_effects.Balance, -1d, 1d));
            
            var enabled = _effects.EqualizerEnabled;
            
            if (_preampFx != 0)
            {
                var preamp = enabled ? Math.Clamp(_effects.Preamp, AudioEffects.MinGain, AudioEffects.MaxGain) : 0d;
                Bass.FXSetParameters(_preampFx, new BfxVolumeParameters
                {
                    fVolume = (float)Math.Pow(10d, preamp / 20d) // dB -> linear
                });
            }
            
            if (_equalizerFx != 0)
            {
                // a band can't be centered above half of the sample rate (low-quality files): such bands move below it
                var limit = Bass.ChannelGetInfo(_playbackStream).Frequency * 0.45f;
                for (var i = 0; i < AudioEffects.Frequencies.Count; i++)
                {
                    Bass.FXSetParameters(_equalizerFx, new PeakEQParameters
                    {
                        lBand = i,
                        fBandwidth = 1f, // octaves: the bands are one octave apart
                        fCenter = Math.Min(AudioEffects.Frequencies[i], limit),
                        fGain = enabled ? (float)_effects.GetGain(i) : 0f
                    });
                }
            }
        }
    }
    
    private void LoadPlugin(string nameLinux, string nameWindows)
    {
        var targetLib = OperatingSystem.IsLinux() ? nameLinux : nameWindows;
        // Linux: next to libbass.so, a plugin looks for it in its own folder (see the csproj)
        var folder = OperatingSystem.IsLinux() ? AppContext.BaseDirectory : Path.Combine(AppContext.BaseDirectory, "runtimes", "win-x64", "native");
        var pluginHandle = Bass.PluginLoad(Path.Combine(folder, targetLib));
        if (pluginHandle == 0)
        {
            Log.Write(LogType.CRIT, $"[BassPlayer] Failed to initialize plugin '{targetLib}': '{Bass.LastError}'");
        }
        else
        {
            PluginHandsles[targetLib] = pluginHandle;
        }
    }
}