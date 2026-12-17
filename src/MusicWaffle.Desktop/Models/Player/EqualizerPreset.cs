using System.Collections.Generic;
using MusicWaffle.Localization;

namespace MusicWaffle.Desktop.Models.Player;

/// <summary>
/// Ready-made band gains (dB) for the equalizer, in the order of "AudioEffects.Frequencies". The preamp is not part of it
/// </summary>
internal sealed class EqualizerPreset
{
    public static IReadOnlyList<EqualizerPreset> All { get; } =
    [
        new("Equalizer_Preset_Flat",          [  0,   0,   0,   0,   0,   0,   0,   0,   0,   0]),
        new("Equalizer_Preset_Rock",          [  5,   6,   4,  -1,  -4,  -3,   1,   5,   6,   5]),
        new("Equalizer_Preset_Pop",           [ -2,   2,   5,   2,  -1,   1,   4,   5,   3,   1]),
        new("Equalizer_Preset_Jazz",          [  3,   4,   5,   3,   0,  -1,  -2,   0,   2,   3]),
        new("Equalizer_Preset_Classical",     [  4,   4,   2,   0,   0,   0,   0,   2,   4,   5]),
        new("Equalizer_Preset_Vocal",         [ -4,  -3,  -1,   1,   3,   5,   6,   4,   1,   0]),
        new("Equalizer_Preset_BassBoost",     [  4,   8,   8,   5,   1,   0,   0,   0,   0,   0]),
        new("Equalizer_Preset_TrebleBoost",   [  0,   0,   0,   0,   0,   1,   3,   6,   7,   5]),
        new("Equalizer_Preset_BassBoostMax",  [ 12,  12,   8,   3,   0,   0,   0,   0,   0,   0]),
        new("Equalizer_Preset_CheapEarplugs", [-12, -10,  -6,  -2,   0,   2,   5,   7,   4,  -4]),
        new("Equalizer_Preset_Barrel",        [  0,   2,   7,   9,   7,   2,  -5, -10, -12, -12]),
        new("Equalizer_Preset_LargeRoom",     [  1,   2,   0,  -5,  -6,  -3,   1,   3,   5,   6]),
        new("Equalizer_Preset_Trading",       [ -8,  -4,   0,   2,   2,   0,  -3,  -4,  -3,  -5]),
    ];
    
    public string NameKey { get; }
    public double[] Gains { get; }
    public string Name => LocalizationManager.Instance[NameKey];
    
    public EqualizerPreset(string nameKey, double[] gains)
    {
        NameKey = nameKey;
        Gains = gains;
    }
}
