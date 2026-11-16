namespace MusicWaffle.Core.Search;

/// <summary>
/// One piece of a wildcard pattern: literal text, "?" or "*"
/// </summary>
public class SearchPatternPart
{
    public SearchPatternPartKind Kind { get; }
    
    public string Text { get; }
    
    public SearchPatternPart(SearchPatternPartKind kind, string text = "")
    {
        Kind = kind;
        Text = text;
    }
}
