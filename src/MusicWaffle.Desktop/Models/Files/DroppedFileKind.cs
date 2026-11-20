namespace MusicWaffle.Desktop.Models.Files;

/// <summary>
/// What the files dropped onto the app from outside are
/// </summary>
internal enum DroppedFileKind
{
    /// <summary>
    /// Not accepted: a folder, a file of another format, a mix of tracks and playlists
    /// </summary>
    None,
    Tracks,
    Playlists,
}