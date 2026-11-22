namespace MusicWaffle.Core.Search;

/// <summary>
/// All children must match
/// </summary>
internal class AndNode : SearchNodeBase
{
    public IReadOnlyList<SearchNodeBase> Children { get; }
    
    public AndNode(IReadOnlyList<SearchNodeBase> children)
    {
        Children = children;
    }
}
