namespace MusicWaffle.Desktop.Models.Files;

/// <summary>
/// The folder files dropped from outside go into, and what they have to be
/// </summary>
internal sealed class DropFolder
{
    public string Directory { get; }
    public DroppedFileKind Kind { get; }
    
    public DropFolder(string directory, DroppedFileKind kind)
    {
        Directory = directory;
        Kind = kind;
    }
}