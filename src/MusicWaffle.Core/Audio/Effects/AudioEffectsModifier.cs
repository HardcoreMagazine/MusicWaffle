using MusicWaffle.Core.Audio.Models;
using SoundFlow.Abstracts;
using SoundFlow.Enums;
using SoundFlow.Modifiers;
using SoundFlow.Structs;

namespace MusicWaffle.Core.Audio.Effects;

/// <summary>
/// The equalizer bands and the balance of AudioEffects, applied to the sound of one player.
/// The bands are SoundFlow's own equalizer; the balance is applied after it
/// </summary>
public sealed class AudioEffectsModifier : SoundModifier
{
    private readonly float _sampleRate;
    private readonly int _channels;
    private readonly ParametricEqualizer _equalizer;
    private readonly object _lock = new();
    private float _leftGain = 1f;
    private float _rightGain = 1f;
    
    public AudioEffectsModifier(AudioFormat format)
    {
        _sampleRate = format.SampleRate;
        _channels = format.Channels;
        _equalizer = new ParametricEqualizer(format);
        
        // a band cannot be centered above half the sample rate (low-quality files), so such bands are moved below it
        var limit = _sampleRate * 0.45f;
        var bands = new List<EqualizerBand>();
        foreach (var frequency in AudioEffects.Frequencies)
        {
            var center = Math.Min(frequency, limit);
            bands.Add(new EqualizerBand(FilterType.Peaking, center, 0f, OctaveQ(center)));
        }
        
        // the bands are added once: the equalizer follows the changes of their gains
        _equalizer.AddBands(bands);
    }
    
    /// <summary>
    /// Safe to call while the sound plays. A band with no gain leaves the sound untouched, and switching it on or off does not click
    /// </summary>
    public void Apply(AudioEffects effects)
    {
        var enabled = effects.EqualizerEnabled;
        for (var band = 0; band < _equalizer.Bands.Count; band++)
        {
            _equalizer.Bands[band].GainDb = enabled ? (float)effects.GetGain(band) : 0f;
        }
        
        // at the center both sides stay at full volume; moving to one side only turns the other side down
        var balance = (float)Math.Clamp(effects.Balance, -1d, 1d);
        lock (_lock)
        {
            _leftGain = Math.Min(1f, 1f - balance);
            _rightGain = Math.Min(1f, 1f + balance);
        }
    }
    
    public override void Process(Span<float> buffer, int channels)
    {
        _equalizer.Process(buffer, channels);
        
        float left;
        float right;
        lock (_lock)
        {
            left = _leftGain;
            right = _rightGain;
        }
        
        for (var i = 0; i < buffer.Length; i++)
        {
            buffer[i] = Balanced(buffer[i], i % channels, channels, left, right);
        }
    }
    
    public override float ProcessSample(float sample, int channel)
    {
        float left;
        float right;
        lock (_lock)
        {
            left = _leftGain;
            right = _rightGain;
        }
        
        return Balanced(_equalizer.ProcessSample(sample, channel), channel, _channels, left, right);
    }
    
    // the balance moves the front pair; mono sound has no sides
    private static float Balanced(float sample, int channel, int channels, float left, float right)
    {
        return channels < 2 ? sample : channel switch
        {
            0 => sample * left,
            1 => sample * right,
            _ => sample
        };
    }
    
    // Q of a peak band one octave wide (the bands are one octave apart); the width follows the frequency, as in the Audio EQ Cookbook
    private float OctaveQ(float frequency)
    {
        var omega = 2f * MathF.PI * frequency / _sampleRate;
        return 1f / (2f * MathF.Sinh(MathF.Log(2f) / 2f * omega / MathF.Sin(omega)));
    }
}
