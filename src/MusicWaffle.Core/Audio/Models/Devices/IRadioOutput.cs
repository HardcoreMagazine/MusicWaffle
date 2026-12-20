namespace MusicWaffle.Core.Audio.Models.Devices;

/// <summary>
/// Where the sound of a radio stream goes. Disposing it stops the sound and lets go of the device
/// </summary>
internal interface IRadioOutput : IDisposable
{
    /// <summary>
    /// The device has not asked for sound for a while: it was unplugged or switched off
    /// </summary>
    public bool IsLost { get; }
    
    /// <summary>
    /// The application volume changed; apply the new value
    /// </summary>
    public void ApplyVolume();
}