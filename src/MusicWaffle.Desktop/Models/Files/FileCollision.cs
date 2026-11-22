namespace MusicWaffle.Desktop.Models.Files;

/// <summary>
/// What to do with a file whose name is already taken in the folder it is moved to
/// </summary>
internal enum FileCollision
{
    Replace,
    Skip,
    KeepBoth,
}