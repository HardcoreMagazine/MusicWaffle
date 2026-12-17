namespace MusicWaffle.Desktop.Models.Files;

/// <summary>
/// The answer to a file name that is taken in the folder the file is moved to: what to do with the file,
/// and whether the same goes for the next files of the batch
/// </summary>
internal sealed class CollisionAnswer
{
    public FileCollision Choice { get; }
    public bool ApplyToAll { get; }
    
    public CollisionAnswer(FileCollision choice, bool applyToAll)
    {
        Choice = choice;
        ApplyToAll = applyToAll;
    }
}