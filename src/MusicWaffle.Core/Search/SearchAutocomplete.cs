using MusicWaffle.Core.Search.Models;
using MusicWaffle.Core.Search.Models.Tokens;

namespace MusicWaffle.Core.Search;

/// <summary>
/// Suggests field names while a word is typed ("art" offers artist and albumartist). Values are never suggested,
/// and nothing is ever forced: the caller shows the list and the user accepts one or keeps typing
/// </summary>
public static class SearchAutocomplete
{
    private const int MaxSuggestions = 8;
    
    /// <summary>
    /// Null when there is nothing to offer at the caret
    /// </summary>
    /// <param name="text">The text as typed</param>
    /// <param name="caret">Caret position in the text</param>
    /// <param name="defaultTarget">The type searched when the text names none (type:station)</param>
    public static SearchSuggestionSet? GetSuggestions(string? text, int caret, SearchTarget defaultTarget, SearchOptions options)
    {
        var normalized = SearchNormalizer.Normalize(text);
        if (caret <= 0 || caret > normalized.Length)
        {
            return null;
        }
        
        // only at the end of a word: "ar|tist" offers nothing, and neither does "artist|:queen"
        if (caret < normalized.Length && normalized[caret] is ':' or '=' or '<' or '>')
        {
            return null;
        }
        
        var tokens = SearchLexer.Tokenize(normalized);
        var index = tokens.FindIndex(x => x is { Kind: SearchTokenKind.Word, IsValue: false } && x.End == caret);
        if (index < 0 || IsValuePosition(tokens, index, options))
        {
            return null;
        }
        
        var word = tokens[index];
        var typed = word.Text;
        var start = word.Start;
        var target = SearchParser.Parse(normalized, options).Target ?? defaultTarget;
        
        // the optional type in front of the field: track.art
        var dot = typed.IndexOf('.');
        if (dot > 0)
        {
            if (!SearchSchemas.TryParseTarget(typed[..dot], out var qualified))
            {
                return null;
            }
            target = qualified;
            typed = typed[(dot + 1)..];
            start += dot + 1;
        }
        
        if (typed.Length == 0 || !char.IsLetter(typed[0]))
        {
            return null;
        }
        
        var matcher = new SearchTextMatcher(options.Culture);
        var starting = new List<string>();
        var containing = new List<string>();
        foreach (var name in GetNames(target, options))
        {
            if (matcher.StartsWith(name, typed))
            {
                starting.Add(name);
            }
            else
            {
                if (matcher.Contains(name, typed))
                {
                    containing.Add(name);
                }
            }
        }
        
        var names = starting
            .OrderBy(x => x.Length)
            .Concat(containing.OrderBy(x => x.Length))
            .Take(MaxSuggestions)
            .ToList(); // shorter names first (stable)
        
        return names.Count > 0 ? new SearchSuggestionSet(start, typed.Length, names) : null;
    }
    
    /// <summary>
    /// A value is expected here, not a field: "artist like qu", "artist contains qu"
    /// </summary>
    private static bool IsValuePosition(List<SearchToken> tokens, int index, SearchOptions options)
    {
        return index >= 2
            && tokens[index - 1] is { Kind: SearchTokenKind.Word } word
            && (word.Text.Equals("like", StringComparison.OrdinalIgnoreCase) || word.Text.Equals("contains", StringComparison.OrdinalIgnoreCase))
            && tokens[index - 2] is { Kind: SearchTokenKind.Word } field
            && (field.Text.Equals("type", StringComparison.OrdinalIgnoreCase) || SearchSchemas.TryGetKind(field.Text, options, out _));
    }
    
    private static IEnumerable<string> GetNames(SearchTarget target, SearchOptions options)
    {
        var names = target switch
        {
            SearchTarget.Track => SearchSchemas.Tracks.GetNames(options),
            SearchTarget.Station => SearchSchemas.Stations.GetNames(options),
            _ => SearchSchemas.Playlists.GetNames(options)
        };
        
        return names.Append("type").Distinct(StringComparer.OrdinalIgnoreCase);
    }
}
