using MusicWaffle.Core.Search.Models.Nodes;

namespace MusicWaffle.Core.Search.Models;

/// <summary>
/// Result of reading the typed text. Fields are not checked yet - that happens when the
/// query is compiled for a target
/// </summary>
internal class ParsedSearch
{
    /// <summary>
    /// Null when the text holds no condition (empty text, or only a type)
    /// </summary>
    public SearchNodeBase? Root { get; }
    
    /// <summary>
    /// The type typed in the text (type:station or station.genre:jazz). Null when none
    /// </summary>
    public SearchTarget? Target { get; }
    
    public IReadOnlyList<SearchError> Errors { get; }
    
    public bool IsValid => Errors.Count == 0;
    
    public ParsedSearch(SearchNodeBase? root, SearchTarget? target, IReadOnlyList<SearchError> errors)
    {
        Root = root;
        Target = target;
        Errors = errors;
    }
}
