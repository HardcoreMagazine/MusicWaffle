using MusicWaffle.Plugins.Services;

namespace MusicWaffle.Plugins.Models;

/// <summary>
/// What an action of the track editor works on
/// </summary>
public sealed record EditorContext
{
    public required EditorSlot Slot { get; init; }
    
    /// <summary>
    /// The shown track as it was when the editor showed it (before the changes of the user)
    /// </summary>
    public required TrackInfo Track { get; init; }
    
    public required IEditorSession Session { get; init; }
}
