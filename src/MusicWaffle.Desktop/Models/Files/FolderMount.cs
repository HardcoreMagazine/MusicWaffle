namespace MusicWaffle.Desktop.Models.Files;

/// <summary>
/// The mount a folder lives on: its device (what the file system is) and where it is mounted
/// </summary>
internal sealed class FolderMount
{
    public string Device { get; }
    public string MountPoint { get; }
    
    public FolderMount(string device, string mountPoint)
    {
        Device = device;
        MountPoint = mountPoint;
    }
}