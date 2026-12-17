using MusicWaffle.Core.Search.Models;
using MusicWaffle.Core.Search.Models.Builder;

namespace MusicWaffle.Core.Search;

/// <summary>
/// Writes search text for the query builder: one condition at a time, and the conditions joined together.
/// Lives next to the language, so the quoting rules are in one place. Every method returns null while
/// the condition is not complete (no value yet), such a condition is left out
/// </summary>
public static class SearchQueryBuilder
{
    private static readonly string[] Keywords = ["and", "or", "not", "like", "contains"];
    
    /// <summary>
    /// Plain word or phrase, looked up in the main fields
    /// </summary>
    public static string? AnyText(string? value)
    {
        var clean = Clean(value);
        return clean.Length == 0 ? null : Quote(clean);
    }
    
    public static string? Text(string field, SearchTextCondition condition, string? value)
    {
        var clean = Clean(value);
        if (clean.Length == 0)
        {
            return null;
        }
        
        return condition switch
        {
            SearchTextCondition.Is => $"{field}={Quote(clean)}",
            SearchTextCondition.StartsWith => $"{field} like \"{clean}*\"",
            SearchTextCondition.EndsWith => $"{field} like \"*{clean}\"",
            _ => $"{field}:{Quote(clean)}"
        };
    }
    
    /// <summary>
    /// Numbers, durations, sizes and dates. Unit is added to a size typed without one
    /// </summary>
    public static string? Number(string field, SearchFieldKind kind, SearchNumberCondition condition, 
        string? value, string? value2 = null, string? unit = null)
    {
        var first = Compact(value, kind, unit);
        if (first.Length == 0)
        {
            return null;
        }
        
        if (condition == SearchNumberCondition.Between)
        {
            var second = Compact(value2, kind, unit);
            return second.Length == 0 ? null : $"{field}:{first}..{second}";
        }
        
        var op = condition switch
        {
            SearchNumberCondition.GreaterThan => ">",
            SearchNumberCondition.AtLeast => ">=",
            SearchNumberCondition.LessThan => "<",
            SearchNumberCondition.AtMost => "<=",
            _ => kind == SearchFieldKind.Date ? ":" : "="
        };
        return $"{field}{op}{first}";
    }
    
    public static string YesNo(string field, bool yes)
    {
        return $"{field}:{(yes ? "yes" : "no")}";
    }
    
    public static string Not(string part)
    {
        return $"NOT {part}";
    }
    
    /// <summary>
    /// Conditions top to bottom, each with the word that joins it to everything above it. Read strictly in that order:
    /// brackets are written wherever AND meets OR, so "A OR B AND C" means (A OR B) AND C
    /// </summary>
    public static string Join(IReadOnlyList<SearchQueryPart> parts)
    {
        var text = string.Empty;
        string? last = null;
        
        for (var i = 0; i < parts.Count; i++)
        {
            if (i == 0)
            {
                text = parts[i].Text;
                continue;
            }
            
            var word = parts[i].IsOr ? "OR" : "AND";
            if (last != null && last != word)
            {
                text = $"({text})";
            }
            text = $"{text} {word} {parts[i].Text}";
            last = word;
        }
        
        return text;
    }
    
    /// <summary>
    /// Quotes the value when written bare it would be read as something else: a space, an operator,
    /// a bracket, a leading minus or a keyword
    /// </summary>
    public static string Quote(string value)
    {
        var needs = value.Length == 0
                    || value[0] == '-'
                    || value.Any(c => char.IsWhiteSpace(c) || c is '"' or '(' or ')' or '<' or '>' or '=' or ':' or '*' or '?')
                    || Keywords.Contains(value.ToLowerInvariant());
        return needs ? $"\"{value}\"" : value;
    }
    
    private static string Clean(string? value)
    {
        return (value ?? string.Empty).Replace("\"", string.Empty).Trim();
    }
    
    /// <summary>
    /// Number without spaces ("5 mb" -> "5mb"), size gets the unit unless one was typed
    /// </summary>
    private static string Compact(string? value, SearchFieldKind kind, string? unit)
    {
        var text = string.Concat((value ?? string.Empty).Where(c => !char.IsWhiteSpace(c) && c != '"'));
        if (text.Length > 0 && kind == SearchFieldKind.Size && !string.IsNullOrEmpty(unit) && !char.IsLetter(text[^1]))
        {
            text += unit;
        }
        return text;
    }
}
