using System.Runtime.InteropServices;
using ManagedBass;

namespace MusicWaffle.Core.Audio.Effects;

/// <summary>
/// BASS_FX volume effect (BASS_BFX_VOLUME). ManagedBass maps only the volume effect of BASS itself, which has a different layout
/// </summary>
[StructLayout(LayoutKind.Sequential)]
internal sealed class BfxVolumeParameters : IEffectParameter
{
    public EffectType FXType => EffectType.VolumeBfx;
    
    /// <summary>
    /// Channels the volume applies to
    /// </summary>
    public FXChannelFlags lChannel = FXChannelFlags.All;

    /// <summary>
    /// Linear volume: 0 silent, 1 unchanged, above 1 louder
    /// </summary>
    public float fVolume = 1f;
}
