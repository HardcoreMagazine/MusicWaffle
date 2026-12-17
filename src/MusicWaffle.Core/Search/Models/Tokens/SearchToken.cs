namespace MusicWaffle.Core.Search.Models.Tokens;

/// <summary>
/// One piece of the typed query text, with its position (for highlighting errors)
/// </summary>
internal class SearchToken
{
    public SearchTokenKind Kind { get; }
    
    public string Text { get; }
    
    public int Start { get; }
    
    public int End { get; }
    
    /// <summary>
    /// A word read right after an operator. Never an AND / OR / NOT keyword
    /// </summary>
    public bool IsValue { get; }
    
    /// <summary>
    /// Quoted only: false when the closing quote is missing
    /// </summary>
    public bool IsClosed { get; }
    
    public SearchToken(SearchTokenKind kind, string text, int start, int end, bool isValue = false, bool isClosed = true)
    {
        Kind = kind;
        Text = text;
        Start = start;
        End = end;
        IsValue = isValue;
        IsClosed = isClosed;
    }
}
