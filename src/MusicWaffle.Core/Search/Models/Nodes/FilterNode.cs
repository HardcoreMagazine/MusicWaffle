namespace MusicWaffle.Core.Search.Models.Nodes;

/// <summary>
/// field + operator + value, e.g. artist:queen or year:1980..1989
/// </summary>
internal class FilterNode : SearchNodeBase
{
    /// <summary>
    /// Field name as typed, without the type prefix
    /// </summary>
    public string Name { get; }
    
    public SearchOperator Operator { get; }
    
    /// <summary>
    /// Raw value as typed. Ranges stay in one piece ("1980..1989")
    /// </summary>
    public string Value { get; }
    
    public bool IsQuoted { get; }
    
    /// <summary>
    /// Where the filter starts and how long it is, for error highlighting
    /// </summary>
    public int Position { get; }
    
    public int Length { get; }
    
    public FilterNode(string name, SearchOperator op, string value, bool isQuoted, int position, int length)
    {
        Name = name;
        Operator = op;
        Value = value;
        IsQuoted = isQuoted;
        Position = position;
        Length = length;
    }
}
