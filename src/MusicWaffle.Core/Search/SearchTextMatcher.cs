using System.Collections.Concurrent;
using System.Globalization;
using System.Text;
using MusicWaffle.Core.Search.Models.Patterns;

namespace MusicWaffle.Core.Search;

/// <summary>
/// Compares text the way people read it: ignores case, accents, width and kana type by the rules
/// of one culture (the app locale). Swedish "å" is not "a", Turkish "I" is not "i"
/// </summary>
internal class SearchTextMatcher
{
    private const CompareOptions Options = CompareOptions.IgnoreCase 
                                           | CompareOptions.IgnoreNonSpace 
                                           | CompareOptions.IgnoreKanaType 
                                           | CompareOptions.IgnoreWidth;
    
    private static readonly ConcurrentDictionary<string, bool> QuickCheckSupport = new();
    
    private readonly CompareInfo _compare;
    private readonly bool _quickCheck;
    
    public SearchTextMatcher(CultureInfo culture)
    {
        _compare = culture.CompareInfo;
        _quickCheck = QuickCheckSupport.GetOrAdd(culture.Name, _ => IsQuickCheckSafe(_compare));
    }
    
    /// <summary>
    /// The value holds the text somewhere
    /// </summary>
    public bool Contains(string? value, string text)
    {
        if (string.IsNullOrEmpty(value))
        {
            return false;
        }
        
        // A fast pre-check for plain English text: where an ordinal search finds nothing, the culture-aware one finds nothing too.
        // Only when it finds something is the (much slower) culture-aware search needed
        if (_quickCheck && Ascii.IsValid(value) && Ascii.IsValid(text) && !value.Contains(text, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }
        
        return _compare.IndexOf(SearchNormalizer.FoldApostrophes(value), text, Options) >= 0;
    }
    
    /// <summary>
    /// The value starts with the text
    /// </summary>
    public bool StartsWith(string? value, string text)
    {
        return !string.IsNullOrEmpty(value) && _compare.IsPrefix(value, text, Options);
    }
    
    /// <summary>
    /// The whole value (without spaces around it) is the text
    /// </summary>
    public bool IsEqual(string? value, string text)
    {
        return _compare.Compare(SearchNormalizer.FoldApostrophes(value?.Trim() ?? string.Empty), text, Options) == 0;
    }
    
    /// <summary>
    /// The value matches the wildcard pattern: all of it (spaces around it are ignored), or a part of it for fragment patterns
    /// </summary>
    public bool Matches(string? value, SearchPattern pattern)
    {
        var text = SearchNormalizer.FoldApostrophes(pattern.IsFragment ? value ?? string.Empty : value?.Trim() ?? string.Empty);
        var parts = pattern.Parts;
        
        var partIndex = 0;
        var textIndex = 0;
        var starPart = -1; // where the last '*' is, and how far into the text it has been stretched
        var starText = 0;
        
        while (true)
        {
            if (partIndex < parts.Count)
            {
                var part = parts[partIndex];
                if (part.Kind == SearchPatternPartKind.Many)
                {
                    if (partIndex == parts.Count - 1)
                    {
                        return true;
                    }
                    
                    starPart = partIndex;
                    starText = textIndex;
                    partIndex++;
                    continue;
                }
                
                var used = Consume(text, textIndex, part);
                if (used >= 0)
                {
                    textIndex += used;
                    partIndex++;
                    continue;
                }
            }
            else
            {
                if (textIndex == text.Length)
                {
                    return true;
                }
            }
            
            // no match here: let the last '*' take one more character and try again
            if (starPart < 0 || starText >= text.Length)
            {
                return false;
            }
            
            starText += StringInfo.GetNextTextElementLength(text.AsSpan(starText));
            
            // plain text follows the '*': go straight to where it appears next, not through every position (long lyrics)
            if (parts[starPart + 1].Kind == SearchPatternPartKind.Literal)
            {
                var found = IndexOf(text, starText, parts[starPart + 1].Text);
                if (found < 0)
                {
                    return false;
                }
                starText = found;
            }
            
            textIndex = starText;
            partIndex = starPart + 1;
        }
    }
    
    /// <summary>
    /// Where the literal is found in the text from the start index on, or -1
    /// </summary>
    private int IndexOf(string text, int start, string literal)
    {
        var rest = text.AsSpan(start);
        
        // same pre-check as in Contains
        if (_quickCheck && Ascii.IsValid(rest) && Ascii.IsValid(literal) && !rest.Contains(literal, StringComparison.OrdinalIgnoreCase))
        {
            return -1;
        }
        
        var index = _compare.IndexOf(rest, literal, Options);
        return index < 0 ? -1 : start + index;
    }
    
    /// <summary>
    /// How many characters of the text (from index) the part takes, or -1 when it does not match there
    /// </summary>
    private int Consume(string text, int index, SearchPatternPart part)
    {
        if (part.Kind == SearchPatternPartKind.One)
        {
            return index < text.Length ? StringInfo.GetNextTextElementLength(text.AsSpan(index)) : -1;
        }
        
        return _compare.IsPrefix(text.AsSpan(index), part.Text, Options, out var length) ? length : -1;
    }
    
    /// <summary>
    /// The pre-check is right only when the culture never treats two different plain characters as the same
    /// (Lithuanian "y" and "i", Thai punctuation that counts as nothing). Checks that once per culture
    /// </summary>
    private static bool IsQuickCheckSafe(CompareInfo compare)
    {
        const string symbols = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
        foreach (var a in symbols)
        {
            foreach (var b in symbols)
            {
                if (Differs(b.ToString(), a.ToString()))
                {
                    return false;
                }
            }
        }
        
        foreach (var mark in new[] { "-", ".", "'", " ", "_", "&", "(" })
        {
            if (Differs("xab", mark) || Differs("xa" + mark + "bx", "ab") || Differs("xabx", "a" + mark + "b"))
            {
                return false;
            }
        }
        
        return true;
        
        bool Differs(string value, string text)
        {
            return compare.IndexOf(value, text, Options) >= 0 && !value.Contains(text, StringComparison.OrdinalIgnoreCase);
        }
    }
}
