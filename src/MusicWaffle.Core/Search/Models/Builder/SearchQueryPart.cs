namespace MusicWaffle.Core.Search.Models.Builder;

/// <summary>
/// One condition of the query builder: its text, and the word that joins it to everything above it
/// </summary>
public class SearchQueryPart
{
    public string Text { get; }
    
    /// <summary>
    /// True when the condition is joined with OR, false when with AND
    /// </summary>
    public bool IsOr { get; }
    
    public SearchQueryPart(string text, bool isOr)
    {
        Text = text;
        IsOr = isOr;
    }
}
