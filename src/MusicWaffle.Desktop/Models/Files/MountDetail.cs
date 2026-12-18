namespace MusicWaffle.Desktop.Models.Files;

/// <summary>
/// What the kernel says about a mount: its file system and its device ("major:minor")
/// </summary>
internal sealed class MountDetail
{
    public string FileSystem { get; }
    public string Device { get; }
    
    public MountDetail(string fileSystem, string device)
    {
        FileSystem = fileSystem;
        Device = device;
    }
}