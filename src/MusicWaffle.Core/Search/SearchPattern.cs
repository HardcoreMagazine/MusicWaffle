using MusicWaffle.Core.Search.Models.Patterns;

namespace MusicWaffle.Core.Search;

/// <summary>
/// A wildcard text: '*' is any text, '?' is one character
/// </summary>
internal class SearchPattern
{
    public IReadOnlyList<SearchPatternPart> Parts { get; }
    
    /// <summary>
    /// True when the pattern may match anywhere inside a value (plain words), false when it must match the whole value
    /// </summary>
    public bool IsFragment { get; }
    
    private SearchPattern(IReadOnlyList<SearchPatternPart> parts, bool isFragment)
    {
        Parts = parts;
        IsFragment = isFragment;
    }
    
    public static bool HasWildcard(string text)
    {
        return text.AsSpan().IndexOfAny('*', '?') >= 0;
    }
    
    public static SearchPattern Parse(string text, bool isFragment)
    {
        var parts = new List<SearchPatternPart>();
        var literal = new System.Text.StringBuilder();
        
        if (isFragment)
        {
            parts.Add(new SearchPatternPart(SearchPatternPartKind.Many));
        }
        
        foreach (var c in text)
        {
            if (c is '*' or '?')
            {
                if (literal.Length > 0)
                {
                    parts.Add(new SearchPatternPart(SearchPatternPartKind.Literal, literal.ToString()));
                    literal.Clear();
                }
                
                if (c == '?')
                {
                    parts.Add(new SearchPatternPart(SearchPatternPartKind.One));
                }
                else
                {
                    if (parts.Count == 0 || parts[^1].Kind != SearchPatternPartKind.Many)
                    {
                        parts.Add(new SearchPatternPart(SearchPatternPartKind.Many));
                    }
                }
            }
            else
            {
                literal.Append(c);
            }
        }
        
        if (literal.Length > 0)
        {
            parts.Add(new SearchPatternPart(SearchPatternPartKind.Literal, literal.ToString()));
        }
        if (isFragment && parts[^1].Kind != SearchPatternPartKind.Many)
        {
            parts.Add(new SearchPatternPart(SearchPatternPartKind.Many));
        }
        
        return new SearchPattern(parts, isFragment);
    }
    
    /// <summary>
    /// The same pattern with the text of every literal part passed through the function. Wildcards stay,
    /// literal parts that come out empty are dropped
    /// </summary>
    public SearchPattern ConvertLiterals(Func<string, string> convert)
    {
        var parts = new List<SearchPatternPart>();
        foreach (var part in Parts)
        {
            if (part.Kind != SearchPatternPartKind.Literal)
            {
                parts.Add(part);
                continue;
            }
        
            var text = convert(part.Text);
            if (text.Length > 0)
            {
                parts.Add(new SearchPatternPart(SearchPatternPartKind.Literal, text));
            }
        }
    
        return new SearchPattern(parts, IsFragment);
    }
}
