using System;
using System.Threading.Tasks;
using MusicWaffle.Desktop.Models.Files;

namespace MusicWaffle.Desktop.Services.Library;

/// <summary>
/// Moves the files dropped onto the app from outside into a folder, whatever they are
/// </summary>
internal static class DroppedFilesMoveService
{
    /// <param name="directory">Where the files go (the playlists folder for playlists)</param>
    /// <param name="resolve">Answers what to do with a name that is taken in the folder (see "FileMover")</param>
    /// <returns>Number of the files moved</returns>
    public static Task<int> MoveAsync(DroppedFiles files, string directory, string playlistsDirectory, 
        Func<string, Task<(FileCollision Choice, bool ApplyToAll)>> resolve)
    {
        return files.Kind switch
        {
            DroppedFileKind.Tracks => TrackMoveService.MoveFilesAsync(files.Paths, directory, playlistsDirectory, resolve),
            DroppedFileKind.Playlists => PlaylistManagerService.MoveFilesAsync(files.Paths, directory, resolve),
            _ => Task.FromResult(0)
        };
    }
}