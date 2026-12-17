namespace MusicWaffle.Desktop.Models.Files;

/// <summary>
/// A file that was moved: where it is now, and whether it took the place of a file with the same name
/// </summary>
internal sealed class MovedFile
{
    public string Location { get; }
    public bool Replaced { get; }
    
    public MovedFile(string location, bool replaced)
    {
        Location = location;
        Replaced = replaced;
    }
}