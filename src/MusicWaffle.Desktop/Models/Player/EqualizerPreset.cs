using System.Collections.Generic;
using MusicWaffle.Localization;

namespace MusicWaffle.Desktop.Models.Player;

/// <summary>
/// Ready-made band gains (dB) for the equalizer, in the order of "AudioEffects.Frequencies". The preamp is not part of it
/// </summary>
internal sealed record EqualizerPreset(string NameKey, double[] Gains)
{
    public static IReadOnlyList<EqualizerPreset> All { get; } =
    [
        new("Equalizer_Preset_Flat",        [ 0,  0,  0,  0,  0,  0,  0,  0,  0,  0]),
        new("Equalizer_Preset_Rock",        [ 5,  4,  3,  1, -1, -1,  1,  3,  4,  5]),
        new("Equalizer_Preset_Pop",         [-1,  1,  3,  4,  4,  2,  0, -1, -1, -1]),
        new("Equalizer_Preset_Jazz",        [ 3,  2,  1,  2, -1, -1,  0,  1,  2,  3]),
        new("Equalizer_Preset_Classical",   [ 0,  0,  0,  0,  0,  0, -3, -3, -3, -5]),
        new("Equalizer_Preset_Electronic",  [ 4,  4,  1,  0, -2,  1,  1,  2,  4,  4]),
        new("Equalizer_Preset_Vocal",       [-2, -2, -1,  1,  3,  4,  3,  1,  0, -1]),
        new("Equalizer_Preset_BassBoost",   [ 6,  5,  4,  2,  0,  0,  0,  0,  0,  0]),
        new("Equalizer_Preset_TrebleBoost", [ 0,  0,  0,  0,  0,  1,  3,  4,  5,  6]),
    ];

    public string Name => LocalizationManager.Instance[NameKey];
}
