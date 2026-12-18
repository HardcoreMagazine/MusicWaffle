namespace MusicWaffle.Core.Search.Models.Patterns;

/// <summary>
/// One piece of a wildcard pattern: literal text, "?" or "*"
/// </summary>
internal class SearchPatternPart
{
    public SearchPatternPartKind Kind { get; }
    
    public string Text { get; }
    
    public SearchPatternPart(SearchPatternPartKind kind, string text = "")
    {
        Kind = kind;
        Text = text;
    }
}
