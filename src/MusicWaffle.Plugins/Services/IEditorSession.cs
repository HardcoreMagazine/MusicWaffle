using MusicWaffle.Plugins.Models;

namespace MusicWaffle.Plugins.Services;

/// <summary>
/// The track the editor shows, as the user is editing it (the draft). What is set here is not written into the file: the user does that with
/// Apply (or Previous / Next), just as for text typed by hand. Every call throws InvalidOperationException once the editor has moved to another track or closed
/// </summary>
public interface IEditorSession
{
    /// <summary>
    /// The text as it is in the editor now (typed changes included)
    /// </summary>
    public Task<string?> GetFieldAsync(EditorField field);
    
    /// <summary>
    /// Puts the text into the editor
    /// </summary>
    public Task SetFieldAsync(EditorField field, string? value);
    
    /// <summary>
    /// The picture of this type as it is in the editor now, or null when there is none
    /// </summary>
    public Task<byte[]?> GetPictureAsync(PictureType type);
    
    /// <summary>
    /// Puts the picture (JPEG, PNG) into the editor; null removes it
    /// </summary>
    public Task SetPictureAsync(PictureType type, byte[]? picture);
}
