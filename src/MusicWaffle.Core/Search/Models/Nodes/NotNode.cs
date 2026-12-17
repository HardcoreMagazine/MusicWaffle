namespace MusicWaffle.Core.Search.Models.Nodes;

/// <summary>
/// The operand must not match
/// </summary>
internal class NotNode : SearchNodeBase
{
    public SearchNodeBase Operand { get; }
    
    public NotNode(SearchNodeBase operand)
    {
        Operand = operand;
    }
}
