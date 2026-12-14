namespace MusicWaffle.Core.Audio.Models;

/// <summary>
/// A sound output (speakers, headphones...) of the system.
/// Id is null for the device the system uses by default: it follows the choice of the system
/// </summary>
public sealed class OutputDevice
{
    public string? Id { get; }
    public string Name { get; }
    
    public OutputDevice(string? id, string name)
    {
        Id = id;
        Name = name;
    }
}
