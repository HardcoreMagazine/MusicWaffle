using MusicWaffle.Core.Audio.Models.Playback;

namespace MusicWaffle.Core.Search.Models;

/// <summary>
/// Outcome of one search. Items are rows of the target (LibraryTrack, RadioStation or Playlist)
/// </summary>
public class SearchResult
{
    /// <summary>
    /// What was searched: the type typed in the text, otherwise the one the caller asked for
    /// </summary>
    public SearchTarget Target { get; }
    
    public IReadOnlyList<SearchError> Errors { get; }
    
    public IReadOnlyList<IMediaItem> Items { get; }
    
    /// <summary>
    /// The text holds nothing to search for. The caller shows nothing, and no hint
    /// </summary>
    public bool IsEmpty { get; }
    
    public bool IsValid => Errors.Count == 0;
    
    public SearchResult(SearchTarget target, IReadOnlyList<SearchError> errors, IReadOnlyList<IMediaItem> items, bool isEmpty)
    {
        Target = target;
        Errors = errors;
        Items = items;
        IsEmpty = isEmpty;
    }
}
