using MusicWaffle.Core.Search.Models;

namespace MusicWaffle.Core.Search;

/// <summary>
/// A query ready to run against items of one target
/// </summary>
internal class SearchQuery<T>
{
    public SearchTarget Target { get; }
    
    public IReadOnlyList<SearchError> Errors { get; }
    
    public bool IsValid => Errors.Count == 0;
    
    /// <summary>
    /// True when the text holds nothing to search for. The caller shows nothing, and no hint
    /// </summary>
    public bool IsEmpty { get; }
    
    private readonly Func<T, bool>? _match;
    
    public SearchQuery(SearchTarget target, IReadOnlyList<SearchError> errors, bool isEmpty, Func<T, bool>? match)
    {
        Target = target;
        Errors = errors;
        IsEmpty = isEmpty;
        _match = match;
    }
    
    public bool Matches(T item)
    {
        if (!IsValid || IsEmpty)
        {
            return false;
        }
        
        return _match == null || _match(item); // no condition: only a type was typed, so everything matches
    }
}
