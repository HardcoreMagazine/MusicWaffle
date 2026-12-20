using MusicWaffle.Core.Audio.Output;
using MusicWaffle.Core.Diagnostics;
using SoundFlow.Abstracts.Devices;
using SoundFlow.Components;
using SoundPlaybackState = SoundFlow.Enums.PlaybackState;

namespace MusicWaffle.Core.Audio.Players;

/// <summary>
/// Plays a part of a file on its own output, independent of the main player, at the volume the main player had when the preview was opened
/// </summary>
public sealed class SoundFlowPreviewPlayer : IDisposable
{
    public bool IsPlaying => _player.State == SoundPlaybackState.Playing;
    public double Position => _player.Time;
    
    private readonly AudioPlaybackDevice _device;
    private readonly DecoderDataProvider _provider;
    private readonly SoundPlayer _player;
    
    private SoundFlowPreviewPlayer(AudioPlaybackDevice device, DecoderDataProvider provider, SoundPlayer player)
    {
        _device = device;
        _provider = provider;
        _player = player;
    }
    
    /// <summary>
    /// Returns null when the file cannot be opened. Opening a long file takes a moment, so call it from a background thread
    /// </summary>
    public static SoundFlowPreviewPlayer? Open(string path)
    {
        DecoderDataProvider? provider = null;
        AudioPlaybackDevice? device = null;
        try
        {
            provider = DecoderDataProvider.Open(path);
            var format = provider.Format;
            
            device = AudioHost.CreateDevice(format);
            var player = new SoundPlayer(AudioHost.Engine, format, provider)
            {
                Volume = AudioHost.PanLawGain(format.Channels)
            };
            device.MasterMixer.AddComponent(player);
            device.Start();
            
            return new SoundFlowPreviewPlayer(device, provider, player);
        }
        catch (Exception ex)
        {
            Log.Write(LogType.ERROR, $"[SoundFlowPreviewPlayer] Failed to open '{path}': '{ex.Message}'");
            device?.Dispose();
            provider?.Dispose();
            return null;
        }
    }
    
    public void Play(double start, double end)
    {
        Stop();
        
        // the sound stops at the end by running out of data
        _provider.EndLimit = Math.Min(ToSamples(end), _provider.Length);
        _player.Seek(ToSamples(start));
        _player.Play();
    }
    
    public void Stop() => _player.Pause();
    
    public void Seek(double position) => _player.Seek(ToSamples(position));
    
    public void Dispose()
    {
        _device.MasterMixer.RemoveComponent(_player);
        _player.Dispose(); // disposes the provider as well
        _device.Stop();
        _device.Dispose();
    }
    
    // position in seconds -> sample (all channels together), cut on the frame
    private int ToSamples(double seconds)
    {
        var frames = (long)Math.Round(Math.Max(seconds, 0d) * _player.Format.SampleRate);
        return (int)Math.Min(frames * _player.Format.Channels, int.MaxValue);
    }
}
