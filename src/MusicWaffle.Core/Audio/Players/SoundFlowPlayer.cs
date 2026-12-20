using MusicWaffle.Core.Audio.Effects;
using MusicWaffle.Core.Audio.Models;
using MusicWaffle.Core.Audio.Models.Playback;
using MusicWaffle.Core.Audio.Output;
using MusicWaffle.Core.Diagnostics;
using SoundFlow.Abstracts.Devices;
using SoundFlow.Components;
using SoundFlow.Enums;
using SoundFlow.Structs;
using PlaybackState = MusicWaffle.Core.Audio.Models.Playback.PlaybackState;

namespace MusicWaffle.Core.Audio.Players;

/// <summary>
/// Plays local files on the output device of AudioHost
/// </summary>
public sealed class SoundFlowPlayer : IPlayer, IDisposable
{
    public double Duration => _player?.Duration ?? 0d;
    
    /// <summary>
    /// The output device has not asked for sound for a while (it was unplugged or switched off), so the playing track is stuck
    /// </summary>
    public bool IsOutputLost => State == PlaybackState.Playing 
                                && _device != null 
                                && Environment.TickCount64 - Volatile.Read(ref _lastRenderTick) > OutputLostMs;
    
    /// <summary>
    /// The file of the playing track is open and cannot be written. A small file is read into memory and released at the start
    /// </summary>
    public bool HoldsFile => _provider is { HoldsFile: true };
    
    public PlaybackState State { get; private set; } = PlaybackState.Stopped;
    
    public double Position
    {
        get
        {
            if (_player == null)
            {
                return _lastPosition;
            }
            
            // the decoder may stop a little before its announced length, which also counts as the end
            return _ended ? _player.Duration : _player.Time;
        }
        set
        {
            _lastPosition = value;
            if (_player != null)
            {
                SeekTo(value);
            }
        }
    }
    
    // a device asks for sound every few milliseconds, so a second without a request is not a hiccup
    private const long OutputLostMs = 1000;
    private double _lastPosition = 0d;
    private AudioPlaybackDevice? _device;
    private DecoderDataProvider? _provider;
    private SoundPlayer? _player;
    private AudioEffectsModifier? _effectsModifier;
    private AudioEffects _effects = new();
    private volatile bool _ended;
    private long _lastRenderTick; // when the device last asked for sound
    private bool _isDisposed = false;
    
    public SoundFlowPlayer()
    {
        // the engine takes a moment to start; starting it now avoids a delay at the first track
        _ = Task.Run(() => AudioHost.Engine);
    }
    
    /// <summary>
    /// Equalizer, balance and speed: applied to the playing track at once and to every track started later.
    /// The object is kept, not copied, so call this again after changing it
    /// </summary>
    public void SetEffects(AudioEffects effects)
    {
        _effects = effects;
        ApplyEffects();
    }
    
    public void SetVolume(double value)
    {
        AudioHost.Volume = (float)(Math.Clamp(value, 0d, 100d) / 100d);
        if (_device != null)
        {
            _device.MasterMixer.Volume = AudioHost.MixerGain(_device.Format.Channels);
        }
    }
    
    public void Play(IMediaItem track)
    {
        if (File.Exists(track.Location))
        {
            // only one track can play at a time
            Stop();
            
            try
            {
                StartTrack(track.Location);
            }
            catch (Exception ex)
            {
                Log.Write(LogType.ERROR, $"[SoundFlowPlayer] Failed to open '{track.Location}': '{ex.Message}'");
                ReleaseTrack();
            }
        }
    }
    
    public void Pause()
    {
        if (State == PlaybackState.Playing && _player != null)
        {
            _player.Pause();
            State = PlaybackState.Paused;
        }
    }
    
    public void Resume()
    {
        if (State == PlaybackState.Paused && _player != null)
        {
            _player.Play();
            State = PlaybackState.Playing;
        }
    }
    
    public void Stop()
    {
        ReleaseTrack();
        
        if (State is PlaybackState.Playing or PlaybackState.Paused)
        {
            _lastPosition = 0d;
        }
        
        State = PlaybackState.Stopped;
    }
    
    /// <summary>
    /// Stops and releases the output device. The next Play opens it again, on whichever device is available then
    /// </summary>
    public void ReleaseOutput()
    {
        Stop();
        ReleaseDevice();
    }
    
    public void Dispose()
    {
        if (!_isDisposed)
        {
            Stop();
            ReleaseDevice();
            GC.SuppressFinalize(this);
            
            _isDisposed = true;
        }
    }
    
    private void StartTrack(string path)
    {
        var provider = DecoderDataProvider.Open(path);
        _provider = provider;
        
        // the sound keeps the rate and the channels of the file: the device is opened to match them
        var format = provider.Format;
        EnsureDevice(format);
        
        var player = new SoundPlayer(AudioHost.Engine, format, provider);
        _player = player;
        
        _effectsModifier = new AudioEffectsModifier(format);
        player.AddModifier(_effectsModifier);
        ApplyEffects();
        player.PlaybackEnded += OnPlaybackEnded;
        provider.EndOfStreamReached += OnEndOfStream;
        
        // use _lastPosition when the user moved the position before pressing play
        if (_lastPosition > 0d)
        {
            SeekTo(_lastPosition);
        }
        
        _device!.MasterMixer.AddComponent(player);
        player.Play();
        
        State = PlaybackState.Playing;
    }
    
    // opens the device for the format, unless the one that is open already has it
    private void EnsureDevice(AudioFormat format)
    {
        if (_device is not { IsDisposed: false }
            || _device.Format.SampleRate != format.SampleRate
            || _device.Format.Channels != format.Channels)
        {
            ReleaseDevice();
            _device = AudioHost.CreateDevice(format);
            _device.OnAudioProcessed += OnRendered;
            Volatile.Write(ref _lastRenderTick, Environment.TickCount64);
            _device.Start();
        }
    }
    
    private void ApplyEffects()
    {
        if (_player != null && _effectsModifier != null)
        {
            _effectsModifier.Apply(_effects);
            
            // the preamp lowers the sound before the bands, only with the equalizer on
            var preamp = _effects.EqualizerEnabled 
                ? Math.Clamp(_effects.Preamp, AudioEffects.MinGain, AudioEffects.MaxGain) 
                : 0d;
            _player.Volume = (float)Math.Pow(10d, preamp / 20d) * AudioHost.PanLawGain(_player.Format.Channels); // convert dB to a linear factor
            
            // the speed changes, the pitch stays the same
            _player.PlaybackSpeed = (float)Math.Clamp(_effects.Speed, AudioEffects.MinSpeed, AudioEffects.MaxSpeed);
        }
    }
    
    private void SeekTo(double seconds)
    {
        if (_player != null && _provider != null)
        {
            var channels = _player.Format.Channels;
            var frames = (long)Math.Round(Math.Clamp(seconds, 0d, _player.Duration) * _player.Format.SampleRate);
            _player.Seek((int)Math.Min(frames * channels, _provider.Length));
            
            // the sound ran out before: a seek brings it back
            if (_ended && State == PlaybackState.Playing)
            {
                _ended = false;
                _player.Play();
            }
        }
    }
    
    // raised on the audio thread
    private void OnPlaybackEnded(object? sender, EventArgs args)
    {
        // the state stays "playing" because the owner decides what comes next; the position tells that it is the end
        _ended = true;
    }
    
    // raised on the audio thread
    private void OnEndOfStream(object? sender, EventArgs args)
    {
        // a file of unknown length never ends for the player (it takes it for a live stream): without a duration there is no "end" to read from the position
        if (_player?.Duration <= 0f)
        {
            State = PlaybackState.Stopped;
        }
    }
    
    private void ReleaseTrack()
    {
        var player = _player;
        _player = null;
        _effectsModifier = null;
        _ended = false;
        
        if (player != null)
        {
            player.PlaybackEnded -= OnPlaybackEnded;
            _device?.MasterMixer.RemoveComponent(player);
            player.Dispose(); // disposes the provider as well
        }
        
        _provider?.Dispose(); // a track that failed to start has no player
        _provider = null;
    }
    
    private void ReleaseDevice()
    {
        if (_device != null)
        {
            _device.OnAudioProcessed -= OnRendered;
            _device.Stop();
            _device.Dispose();
            _device = null;
        }
    }
    
    // raised on the audio thread, every time the device asks for sound
    private void OnRendered(Span<float> samples, Capability capability)
    {
        Volatile.Write(ref _lastRenderTick, Environment.TickCount64);
    }
}
