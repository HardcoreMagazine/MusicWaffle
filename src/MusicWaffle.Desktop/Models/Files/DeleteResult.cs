using System.Collections.Generic;

namespace MusicWaffle.Desktop.Models.Files;

/// <summary>
/// What deleting files came to: the files that are gone, and the files the trash could not take. A file that failed is in neither
/// </summary>
internal sealed class DeleteResult
{
    public HashSet<string> Gone { get; }
    public HashSet<string> NotTrashed { get; }
    
    public DeleteResult(HashSet<string> gone, HashSet<string> notTrashed)
    {
        Gone = gone;
        NotTrashed = notTrashed;
    }
}