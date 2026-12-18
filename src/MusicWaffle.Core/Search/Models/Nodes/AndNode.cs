namespace MusicWaffle.Core.Search.Models.Nodes;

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
