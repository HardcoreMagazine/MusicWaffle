using System.Buffers;
using System.Globalization;

namespace MusicWaffle.Core.Search;

/// <summary>
/// Lyrics as they are searched. The database keeps them as written in the file: synced lyrics are one
/// "[mm:ss.fff] text" per line, unsynced ones plain text with line breaks and punctuation.
/// The search form holds only the words: no timestamps, one space between words, no punctuation.
/// The same conversion is applied to the stored lyrics and to the typed value, so both sides always agree
/// </summary>
internal static class SearchLyrics
{
    /// <summary>
    /// Words of the text, separated by single spaces. An apostrophe inside a word stays (don't)
    /// </summary>
    public static string ToSearchText(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }
        
        var buffer = ArrayPool<char>.Shared.Rent(text.Length);
        try
        {
            var length = 0;
            var separated = false;
            
            for (var i = 0; i < text.Length; i++)
            {
                var c = text[i];
                
                if (c is '[' or '<')
                {
                    var end = FindTimestampEnd(text, i);
                    if (end > 0)
                    {
                        i = end - 1;
                        separated = true;
                        continue;
                    }
                }
                
                if (IsApostrophe(c))
                {
                    var insideWord = length > 0 && !separated && i + 1 < text.Length && char.IsLetterOrDigit(text[i + 1]);
                    if (insideWord)
                    {
                        buffer[length++] = '\'';
                    }
                    else
                    {
                        separated = true;
                    }
                    continue;
                }
                
                if (IsWordChar(c))
                {
                    if (separated && length > 0)
                    {
                        buffer[length++] = ' ';
                    }
                    separated = false;
                    buffer[length++] = c;
                }
                else
                {
                    separated = true;
                }
            }
            
            return new string(buffer, 0, length);
        }
        finally
        {
            ArrayPool<char>.Shared.Return(buffer);
        }
    }

    /// <summary>
    /// Index right after a timestamp that starts at the index: [01:23.456]  [1:23]  [01:23:45]  and the word
    /// timestamps of enhanced lyrics &lt;01:23.45&gt;. Zero when there is none
    /// </summary>
    private static int FindTimestampEnd(string text, int index)
    {
        var close = text[index] == '[' ? ']' : '>';
        var i = index + 1;
        
        var minutes = CountDigits(text, i);
        if (minutes is < 1 or > 3)
        {
            return 0;
        }
        i += minutes;
        
        if (i >= text.Length || text[i] != ':' || CountDigits(text, i + 1) != 2)
        {
            return 0;
        }
        i += 3;
        
        if (i < text.Length && text[i] is '.' or ':')
        {
            var fraction = CountDigits(text, i + 1);
            if (fraction is < 1 or > 3)
            {
                return 0;
            }
            i += 1 + fraction;
        }
        
        return i < text.Length && text[i] == close ? i + 1 : 0;
    }
    
    private static int CountDigits(string text, int index)
    {
        var count = 0;
        while (index + count < text.Length && char.IsAsciiDigit(text[index + count]))
        {
            count++;
        }
        return count;
    }
    
    private static bool IsApostrophe(char c)
    {
        return c is '\'' or '‘' or '’' or '‚' or '‛' or '′';
    }
    
    private static bool IsWordChar(char c)
    {
        if (char.IsLetterOrDigit(c) || char.IsSurrogate(c))
        {
            return true;
        }
        // accents and vowel signs of many scripts are separate characters that belong to the word
        var category = char.GetUnicodeCategory(c);
        return category is UnicodeCategory.NonSpacingMark
            or UnicodeCategory.SpacingCombiningMark
            or UnicodeCategory.EnclosingMark;
    }
}