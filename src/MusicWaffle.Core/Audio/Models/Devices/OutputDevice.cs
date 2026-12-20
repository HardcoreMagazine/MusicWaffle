namespace MusicWaffle.Core.Audio.Models.Devices;

/// <summary>
/// A sound output (speakers, headphones...) of the system
/// </summary>
public sealed class OutputDevice
{
    public string Id { get; }
    public string Name { get; }
    
    /// <summary>
    /// Whether the system uses this device by default right now
    /// </summary>
    public bool IsDefault { get; }
    
    public OutputDevice(string id, string name, bool isDefault)
    {
        Id = id;
        Name = name;
        IsDefault = isDefault;
    }
}
