namespace MusicWaffle.Desktop.Models.Files;

/// <summary>
/// One item of a drag from outside the app: its local path (null when it is not a local item) and whether it is a folder
/// </summary>
internal sealed class DroppedItem
{
    public string? Path { get; }
    public bool IsFolder { get; }
    
    public DroppedItem(string? path, bool isFolder)
    {
        Path = path;
        IsFolder = isFolder;
    }
}