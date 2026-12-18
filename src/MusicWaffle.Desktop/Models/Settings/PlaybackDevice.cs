namespace MusicWaffle.Desktop.Models.Settings;

internal class PlaybackDevice
{
    public string? Id { get; init; }
    public string Name { get; init; }
    
    public PlaybackDevice(string? id, string name)
    {
        Id = id;
        Name = name;
    }
    
    public override bool Equals(object? obj) => obj is PlaybackDevice other && other.Id == Id;
    public override int GetHashCode() => Id?.GetHashCode() ?? 0;
}