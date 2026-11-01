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
}