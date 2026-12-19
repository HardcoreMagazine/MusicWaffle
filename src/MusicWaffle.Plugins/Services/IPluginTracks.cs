using MusicWaffle.Plugins.Models;

namespace MusicWaffle.Plugins.Services;

/// <summary>
/// Track files: their content, and changes of it
/// </summary>
public interface IPluginTracks
{
    /// <summary>
    /// Reads the file (not the library). Null when the file does not exist or can not be read. Permission: tracks.read
    /// </summary>
    public Task<TrackDetails?> ReadAsync(string location, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Every picture of the file (one of a kind). Permission: tracks.read
    /// </summary>
    public Task<IReadOnlyList<TrackPicture>> ReadPicturesAsync(string location, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Writes the changes into the file and, when the library knows the file, into the library too, then tells the application (tables, queue, lyrics view...).
    /// A track that is playing is released for the write and continues afterwards. Writes of all plugins go one after another.
    /// Throws when the file does not exist or can not be written: nothing is changed then. Permission: tracks.write
    /// </summary>
    public Task WriteAsync(string location, TrackChanges changes, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Shows plain lyrics in the lyrics view of the active track without writing them into the file (until the track changes
    /// or the lyrics are written). The user can write them from the lyrics view. Only the active track, and only when
    /// it has no plain lyrics of its own. Returns false when the text was not shown. Permission: tracks.read
    /// </summary>
    public Task<bool> SetLyricsPreviewAsync(string location, string lyrics);
    
    /// <summary>
    /// The lyrics view of the track shows a preview (see "SetLyricsPreviewAsync"). Permission: tracks.read
    /// </summary>
    public Task<bool> IsLyricsPreviewAsync(string location);
    
    /// <summary>
    /// Takes the preview of the track out of the lyrics view: it shows what it shows for a track without lyrics.
    /// Returns false when the view of that track shows no preview. Permission: tracks.read
    /// </summary>
    public Task<bool> ClearLyricsPreviewAsync(string location);
}
