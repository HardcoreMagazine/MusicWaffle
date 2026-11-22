using System.Collections.Generic;

namespace MusicWaffle.Desktop.Models.Files;

/// <summary>
/// Local files dropped onto the app from outside (a file manager): what they are and where they are
/// </summary>
internal sealed class DroppedFiles
{
    public DroppedFileKind Kind { get; }
    public IReadOnlyList<string> Paths { get; }
    
    public static readonly DroppedFiles None = new(DroppedFileKind.None, []);
    
    public DroppedFiles(DroppedFileKind kind, IReadOnlyList<string> paths)
    {
        Kind = kind;
        Paths = paths;
    }
}