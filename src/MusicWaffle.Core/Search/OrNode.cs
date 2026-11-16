namespace MusicWaffle.Core.Search;

/// <summary>
/// At least one child must match
/// </summary>
public class OrNode : SearchNodeBase
{
    public IReadOnlyList<SearchNodeBase> Children { get; }
    
    public OrNode(IReadOnlyList<SearchNodeBase> children)
    {
        Children = children;
    }
}
