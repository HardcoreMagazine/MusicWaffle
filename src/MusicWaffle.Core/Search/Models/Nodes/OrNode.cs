namespace MusicWaffle.Core.Search.Models.Nodes;

/// <summary>
/// At least one child must match
/// </summary>
internal class OrNode : SearchNodeBase
{
    public IReadOnlyList<SearchNodeBase> Children { get; }
    
    public OrNode(IReadOnlyList<SearchNodeBase> children)
    {
        Children = children;
    }
}
