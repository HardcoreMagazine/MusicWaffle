namespace MusicWaffle.Desktop.Models;

public class PlaybackDevice
{
    public int Index { get; init; }
    public string Name { get; init; }

    public PlaybackDevice(int index, string name)
    {
        Index = index;
        Name = name;
    }
}