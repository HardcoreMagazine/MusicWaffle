namespace MusicWaffle.Desktop.Models.Settings;

internal class PlaybackDevice
{
    public int Index { get; init; }
    public string Name { get; init; }
    
    public PlaybackDevice(int index, string name)
    {
        Index = index;
        Name = name;
    }
    
    public override bool Equals(object? obj) => obj is PlaybackDevice other && other.Index == Index;
    public override int GetHashCode() => Index;
}