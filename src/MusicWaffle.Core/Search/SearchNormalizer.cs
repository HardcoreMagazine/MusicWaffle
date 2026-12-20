namespace MusicWaffle.Core.Search;

/// <summary>
/// Cleans typed text before it is read. Every character maps to exactly one character,
/// so positions in error messages stay valid
/// </summary>
internal static class SearchNormalizer
{
    public const int MaxLength = 500;
    
    private const string Apostrophes = "‘’‚‛′";
    
    public static string Normalize(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }
        
        return string.Create(Math.Min(text.Length, MaxLength), text, (span, source) =>
        {
            for (var i = 0; i < span.Length; i++)
            {
                span[i] = MapChar(source[i]);
            }
        });
    }
    
    /// <summary>
    /// Typographic apostrophes of stored text become a plain one, so "Don’t" matches "don't"
    /// </summary>
    public static string FoldApostrophes(string text)
    {
        if (text.AsSpan().IndexOfAny(Apostrophes) < 0)
        {
            return text;
        }
        
        return string.Create(text.Length, text, (span, source) =>
        {
            for (var i = 0; i < span.Length; i++)
            {
                span[i] = Apostrophes.Contains(source[i]) ? '\'' : source[i];
            }
        });
    }
    
    private static char MapChar(char c)
    {
        if (char.IsWhiteSpace(c))
        {
            return ' ';
        }
        
        if (c is >= '！' and <= '～')
        {
            return (char)(c - 0xFEE0); // full-width ASCII: ＱＵＥＥＮ ： ＝ （ ） ２０００
        }
        
        if (c is '“' or '”' or '„' or '‟' or '«' or '»')
        {
            return '"';
        }
        
        if (Apostrophes.Contains(c))
        {
            return '\'';
        }
        
        // any other character stays as it is
        return c;
    }
}
