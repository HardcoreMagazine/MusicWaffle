using MusicWaffle.Core.Search.Models.Tokens;

namespace MusicWaffle.Core.Search;

/// <summary>
/// Cuts normalized text into tokens. Never fails: a missing closing quote is flagged on the token
/// </summary>
internal static class SearchLexer
{
    public static List<SearchToken> Tokenize(string text)
    {
        var tokens = new List<SearchToken>();
        var i = 0;
        var afterOperator = false; // the next word is a value and is never split or read as a keyword
        
        while (i < text.Length)
        {
            var c = text[i];
            
            if (char.IsWhiteSpace(c))
            {
                i++;
            }
            else
            {
                switch (c)
                {
                    case '(':
                        tokens.Add(new SearchToken(SearchTokenKind.LeftBracket, "(", i, i + 1));
                        afterOperator = false;
                        i++;
                        break;
                    case ')':
                        tokens.Add(new SearchToken(SearchTokenKind.RightBracket, ")", i, i + 1));
                        afterOperator = false;
                        i++;
                        break;
                    case '"':
                    {
                        var close = text.IndexOf('"', i + 1);
                        var end = close < 0 ? text.Length : close;
                        tokens.Add(new SearchToken(SearchTokenKind.Quoted, text[(i + 1)..end], i,
                            close < 0 ? end : end + 1, isClosed: close >= 0));
                        afterOperator = false;
                        i = close < 0 ? end : end + 1;
                        break;
                    }
                    default:
                    {
                        switch (afterOperator)
                        {
                            case false when c == '-':
                            {
                                // '-' in front of a word means NOT. A lone '-' is ignored
                                if (i + 1 < text.Length && !char.IsWhiteSpace(text[i + 1]))
                                {
                                    tokens.Add(new SearchToken(SearchTokenKind.Not, "-", i, i + 1));
                                }

                                i++;
                                break;
                            }
                            case false when IsOperatorChar(c):
                            {
                                var length = c is '<' or '>' && i + 1 < text.Length && text[i + 1] == '=' ? 2 : 1;
                                tokens.Add(new SearchToken(SearchTokenKind.Operator, text.Substring(i, length), i,
                                    i + length));
                                afterOperator = true;
                                i += length;
                                break;
                            }
                            default:
                            {
                                var end = afterOperator ? ValueEnd(text, i) : WordEnd(text, i);
                                tokens.Add(new SearchToken(SearchTokenKind.Word, text[i..end], i, end,
                                    isValue: afterOperator));
                                afterOperator = false;
                                i = end;
                                break;
                            }
                        }

                        break;
                    }
                }
            }
        }
        
        return tokens;
    }
    
    private static bool IsOperatorChar(char c)
    {
        return c is ':' or '=' or '<' or '>';
    }
    
    private static bool IsTerminator(char c)
    {
        return char.IsWhiteSpace(c) || c is '(' or ')' or '"';
    }
    
    /// <summary>
    /// A value runs until a space, bracket or quote. Operators inside it ("3:00..4:00") are kept
    /// </summary>
    private static int ValueEnd(string text, int start)
    {
        var end = start;
        while (end < text.Length && !IsTerminator(text[end]))
        {
            end++;
        }
        return end;
    }
    
    /// <summary>
    /// A word is cut in front of an operator only when it starts with a letter and that operator is
    /// not part of "://". So "artist:queen" is split, while "3:30" and "http://x" stay whole
    /// </summary>
    private static int WordEnd(string text, int start)
    {
        var canSplit = char.IsLetter(text[start]);
        var end = start;
        while (end < text.Length && !IsTerminator(text[end]))
        {
            if (canSplit && end > start && IsOperatorChar(text[end]) && !IsUrlSeparator(text, end))
            {
                break;
            }
            end++;
        }
        return end;
    }
    
    private static bool IsUrlSeparator(string text, int index)
    {
        return text[index] == ':' && index + 2 < text.Length && text[index + 1] == '/' && text[index + 2] == '/';
    }
}
