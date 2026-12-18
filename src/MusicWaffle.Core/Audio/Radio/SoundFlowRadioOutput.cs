using MusicWaffle.Core.Audio.Models.Devices;
using MusicWaffle.Core.Audio.Output;
using SoundFlow.Abstracts.Devices;
using SoundFlow.Components;
using SoundFlow.Enums;
using SoundFlow.Interfaces;
using SoundFlow.Structs;

namespace MusicWaffle.Core.Audio.Radio;

/// <summary>
/// Plays a radio stream on the output device of AudioHost: the chosen device, the volume and "no sound" apply
/// </summary>
internal sealed class SoundFlowRadioOutput : IRadioOutput
{
    // a device asks for sound every few milliseconds: a second of silence from it is not a hiccup
    public bool IsLost => Environment.TickCount64 - Volatile.Read(ref _lastRenderTick) > OutputLostMs;
    
    private const long OutputLostMs = 1000;
    private readonly AudioPlaybackDevice _device;
    private readonly SoundPlayer _player;
    private long _lastRenderTick; // when the device asked for sound the last time
    private bool _isDisposed = false;
    
    public SoundFlowRadioOutput(AudioFormat format, ISoundDataProvider provider)
    {
        _device = AudioHost.CreateDevice(format);
        try
        {
            _player = new SoundPlayer(AudioHost.Engine, format, provider)
            {
                Volume = AudioHost.PanLawGain(format.Channels)
            };
            _device.OnAudioProcessed += OnRendered;
            _device.MasterMixer.AddComponent(_player);
            Volatile.Write(ref _lastRenderTick, Environment.TickCount64);
            _device.Start();
            _player.Play();
        }
        catch
        {
            _device.OnAudioProcessed -= OnRendered;
            _device.Dispose();
            throw;
        }
    }
    
    public void ApplyVolume()
    {
        _device.MasterMixer.Volume = AudioHost.MixerGain(_device.Format.Channels);
    }
    
    public void Dispose()
    {
        if (!_isDisposed)
        {
            _isDisposed = true;
            _device.OnAudioProcessed -= OnRendered;
            _device.MasterMixer.RemoveComponent(_player);
            _player.Dispose(); // disposes the provider as well
            _device.Stop();
            _device.Dispose();
        }
    }
    
    // raised on the audio thread, every time the device asks for sound
    private void OnRendered(Span<float> samples, Capability capability)
    {
        Volatile.Write(ref _lastRenderTick, Environment.TickCount64);
    }
}