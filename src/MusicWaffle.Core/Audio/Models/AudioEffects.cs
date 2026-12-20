namespace MusicWaffle.Core.Audio.Models;

/// <summary>
/// Equalizer, balance and playback speed of local tracks (radio streams are not affected)
/// </summary>
public sealed class AudioEffects
{
    public const double MinGain = -12d;
    public const double MaxGain = 12d;
    public const double MinSpeed = 0.2d;
    public const double MaxSpeed = 3d;

    /// <summary>
    /// Center frequencies of the equalizer bands, in Hz: one octave apart
    /// </summary>
    public static IReadOnlyList<float> Frequencies { get; } =
    [
        31f,
        62f,
        125f,
        250f,
        500f,
        1000f,
        2000f,
        4000f,
        8000f,
        16000f,
        // 24000f,
        // 32000f,
        // 48000f,
        // 64000f,
    ];

    /// <summary>
    /// Whether the bands and the preamp are applied. Balance and speed work either way
    /// </summary>
    public bool EqualizerEnabled { get; set; } = false;

    /// <summary>
    /// Gain applied before the bands, in dB (MinGain..MaxGain). Lowering it keeps boosted bands from clipping
    /// </summary>
    public double Preamp { get; set; } = 0d;

    /// <summary>
    /// Gain of each band, in dB (MinGain..MaxGain), in the order of "Frequencies"
    /// </summary>
    public double[] Gains { get; set; } = new double[Frequencies.Count];

    /// <summary>
    /// Left-right balance: -1 left only, 0 both, 1 right only
    /// </summary>
    public double Balance { get; set; } = 0d;

    /// <summary>
    /// Playback speed (MinSpeed..MaxSpeed); the pitch stays the same. 1 is normal speed
    /// </summary>
    public double Speed { get; set; } = 1d;

    /// <summary>
    /// Gain of the band, or 0 when the band is missing (settings saved by an older version)
    /// </summary>
    public double GetGain(int band)
    {
        return Gains != null && band >= 0 && band < Gains.Length
            ? Math.Clamp(Gains[band], MinGain, MaxGain)
            : 0d;
    }
}
