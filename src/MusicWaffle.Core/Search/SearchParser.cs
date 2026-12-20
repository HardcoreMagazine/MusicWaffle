using System.Text;
using MusicWaffle.Core.Search.Models;
using MusicWaffle.Core.Search.Models.Nodes;
using MusicWaffle.Core.Search.Models.Tokens;

namespace MusicWaffle.Core.Search;

/// <summary>
/// Reads typed text into a tree of conditions. NOT binds tighter than AND, AND tighter than OR.
/// Words next to each other are ANDed. Mistakes are returned as errors, never thrown
/// </summary>
internal class SearchParser
{
    private const int MaxDepth = 32;
    
    private static readonly HashSet<string> Units = new(StringComparer.OrdinalIgnoreCase) { "b", "kb", "mb", "gb", "tb", "hz", "khz", "kbps" };
    
    private readonly List<SearchToken> _tokens;
    private readonly SearchOptions _options;
    private readonly List<SearchError> _errors = [];
    
    private SearchTarget? _target;
    private int _index;
    private int _depth;
    private bool _failed;
    
    private SearchParser(List<SearchToken> tokens, SearchOptions options)
    {
        _tokens = tokens;
        _options = options;
    }
    
    public static ParsedSearch Parse(string? text, SearchOptions options)
    {
        var parser = new SearchParser(SearchLexer.Tokenize(SearchNormalizer.Normalize(text)), options);
        return parser.Run();
    }
    
    private ParsedSearch Run()
    {
        var root = ParseOr();
        
        if (!_failed && Peek() is { } leftover)
        {
            Fail("Search_Error_UnexpectedBracket", leftover.Start, leftover.End - leftover.Start, ")");
        }
        
        return new ParsedSearch(_failed ? null : root, _target, _errors);
    }
    
    private SearchNodeBase? ParseOr()
    {
        var children = new List<SearchNodeBase>();
        var startIndex = _index;
        
        while (true)
        {
            var operand = ParseAnd();
            if (_failed)
            {
                return null;
            }
            
            if (operand != null)
            {
                children.Add(operand);
            }
            
            var keyword = Peek();
            if (!IsKeyword(keyword, "OR"))
            {
                break;
            }
            
            if (_index == startIndex)
            {
                Fail("Search_Error_MissingBefore", keyword!.Start, keyword.End - keyword.Start, "OR");
                return null;
            }
            
            Next();
            var after = Peek();
            if (after == null || after.Kind == SearchTokenKind.RightBracket)
            {
                Fail("Search_Error_MissingAfter", keyword!.Start, keyword.End - keyword.Start, "OR");
                return null;
            }
            else
            {
                if (IsKeyword(after, "OR") || IsKeyword(after, "AND"))
                {
                    Fail("Search_Error_UnexpectedKeyword", after.Start, after.End - after.Start, "OR", after.Text);
                    return null;
                }
            }
        }
        
        return Combine(children, false);
    }
    
    private SearchNodeBase? ParseAnd()
    {
        if (IsKeyword(Peek(), "AND"))
        {
            var keyword = Peek()!;
            Fail("Search_Error_MissingBefore", keyword.Start, keyword.End - keyword.Start, "AND");
            return null;
        }
        
        var children = new List<SearchNodeBase>();
        
        while (true)
        {
            var next = Peek();
            if (next == null || next.Kind == SearchTokenKind.RightBracket || IsKeyword(next, "OR"))
            {
                break;
            }
            
            if (IsKeyword(next, "AND"))
            {
                Next();
                var after = Peek();
                if (after == null || after.Kind == SearchTokenKind.RightBracket)
                {
                    Fail("Search_Error_MissingAfter", next.Start, next.End - next.Start, "AND");
                    return null;
                }
                else
                {
                    if (IsKeyword(after, "OR") || IsKeyword(after, "AND"))
                    {
                        Fail("Search_Error_UnexpectedKeyword", after.Start, after.End - after.Start, "AND", after.Text);
                        return null;
                    }
                    else
                    {
                        continue;
                    }
                }
            }
            
            var node = ParseUnary();
            if (_failed)
            {
                return null;
            }
            
            if (node != null)
            {
                children.Add(node);
            }
        }
        
        return Combine(children, true);
    }
    
    private SearchNodeBase? ParseUnary()
    {
        var token = Peek()!;
        if (token.Kind != SearchTokenKind.Not && !IsKeyword(token, "NOT"))
        {
            return ParsePrimary();
        }
        
        Next();
        var after = Peek();
        if (after == null || after.Kind == SearchTokenKind.RightBracket || IsKeyword(after, "AND") || IsKeyword(after, "OR"))
        {
            Fail("Search_Error_MissingAfter", token.Start, token.End - token.Start, "NOT");
            return null;
        }
        
        var operand = ParseUnary();
        return operand == null ? null : new NotNode(operand);
    }
    
    private SearchNodeBase? ParsePrimary()
    {
        var token = Next();
        
        switch (token.Kind)
        {
            case SearchTokenKind.LeftBracket:
                return ParseBrackets(token);
            case SearchTokenKind.Quoted:
                if (!token.IsClosed)
                {
                    Fail("Search_Error_QuoteMissing", token.Start, token.End - token.Start);
                    return null;
                }
                return token.Text.Length == 0 ? null : new WordNode(token.Text, true);
            case SearchTokenKind.Word:
                var next = Peek();
                if (next is { Kind: SearchTokenKind.Operator } 
                    && char.IsLetter(token.Text[0]) 
                    && (next.Start == token.End || IsKnownField(token.Text)))
                {
                    Next();
                    return ParseFilter(token, ToOperator(next.Text));
                }
                else
                {
                    if (next is { Kind: SearchTokenKind.Word, IsValue: false }
                        && IsKnownField(token.Text) && Peek(1) is
                            { Kind: SearchTokenKind.Word or SearchTokenKind.Quoted }
                        && (next.Text.Equals("contains", StringComparison.OrdinalIgnoreCase)
                            || next.Text.Equals("like", StringComparison.OrdinalIgnoreCase)))
                    {
                        Next();
                        return ParseFilter(token, next.Text.Equals("like", StringComparison.OrdinalIgnoreCase)
                            ? SearchOperator.Like
                            : SearchOperator.Contains);
                    }
                }
                return new WordNode(token.Text, false);
            default:
                // an operator with no field in front of it is just text
                if (token.Kind == SearchTokenKind.Operator)
                {
                    return new WordNode(token.Text, false);
                }
                Fail("Search_Error_UnexpectedBracket", token.Start, token.End - token.Start, token.Text);
                return null;
        }
    }
    
    private SearchNodeBase? ParseBrackets(SearchToken open)
    {
        _depth++;
        if (_depth > MaxDepth)
        {
            Fail("Search_Error_TooDeep", open.Start, open.End - open.Start);
            return null;
        }
        
        if (Peek() is { Kind: SearchTokenKind.RightBracket } close)
        {
            Fail("Search_Error_EmptyBrackets", open.Start, close.End - open.Start);
            return null;
        }
        
        var inner = ParseOr();
        if (_failed)
        {
            return null;
        }
        
        if (Peek() is not { Kind: SearchTokenKind.RightBracket })
        {
            Fail("Search_Error_BracketMissing", open.Start, open.End - open.Start);
            return null;
        }
        
        Next();
        _depth--;
        return inner;
    }
    
    /// <summary>
    /// The field and operator are already read. Reads the value after them
    /// </summary>
    private SearchNodeBase? ParseFilter(SearchToken fieldToken, SearchOperator op)
    {
        var valueToken = Peek();
        if (valueToken is not { Kind: SearchTokenKind.Word or SearchTokenKind.Quoted })
        {
            var shown = _tokens[_index - 1].Kind == SearchTokenKind.Operator
                ? fieldToken.Text + _tokens[_index - 1].Text
                : fieldToken.Text;
            Fail("Search_Error_ValueMissing", fieldToken.Start, _tokens[_index - 1].End - fieldToken.Start, shown);
            return null;
        }
        
        Next();
        if (valueToken is { Kind: SearchTokenKind.Quoted, IsClosed: false })
        {
            Fail("Search_Error_QuoteMissing", valueToken.Start, valueToken.End - valueToken.Start);
            return null;
        }
        
        // the optional type in front of the field: track.artist
        var name = fieldToken.Text;
        var dot = name.IndexOf('.');
        if (dot > 0)
        {
            var qualifier = name[..dot];
            name = name[(dot + 1)..];
            if (!SearchSchemas.TryParseTarget(qualifier, out var qualified))
            {
                Fail("Search_Error_UnknownType", fieldToken.Start, dot, qualifier);
                return null;
            }
            if (!AddTarget(qualified, fieldToken.Start, dot))
            {
                return null;
            }
        }
        else
        {
            if (name.Equals("type", StringComparison.OrdinalIgnoreCase))
            {
                if (!SearchSchemas.TryParseTarget(valueToken.Text, out var typed))
                {
                    Fail("Search_Error_UnknownType", valueToken.Start, valueToken.End - valueToken.Start,
                        valueToken.Text);
                    return null;
                }

                AddTarget(typed, fieldToken.Start, valueToken.End - fieldToken.Start);
                return null; // the type is not a condition
            }
        }
        
        var value = valueToken.Text;
        var lastToken = valueToken;
        if (valueToken.Kind == SearchTokenKind.Word 
            && SearchSchemas.TryGetKind(name, _options, out var kind)
            && kind is not (SearchFieldKind.Text or SearchFieldKind.YesNo or SearchFieldKind.Flag))
        {
            value = MergeValue(value, ref lastToken);
        }
        
        return new FilterNode(name, op, value, valueToken.Kind == SearchTokenKind.Quoted, fieldToken.Start, lastToken.End - fieldToken.Start);
    }
    
    /// <summary>
    /// Numbers may have spaces around ".." and a space before their unit: "1980 .. 1989", "5 mb"
    /// </summary>
    private string MergeValue(string value, ref SearchToken last)
    {
        var merged = new StringBuilder(value);
        
        while (Peek() is { Kind: SearchTokenKind.Word } next 
               && !IsKeyword(next, "AND") 
               && !IsKeyword(next, "OR") 
               && !IsKeyword(next, "NOT"))
        {
            var endsWithDots = merged.Length >= 2 && merged[^1] == '.' && merged[^2] == '.';
            var endsWithDigit = char.IsAsciiDigit(merged[^1]);
            
            if (next.Text.StartsWith("..") || endsWithDots || (endsWithDigit && Units.Contains(next.Text)))
            {
                merged.Append(next.Text);
                last = next;
                Next();
            }
            else
            {
                break;
            }
        }
        
        return merged.ToString();
    }
    
    private bool AddTarget(SearchTarget target, int position, int length)
    {
        if (_target.HasValue && _target.Value != target)
        {
            Fail("Search_Error_MixedTypes", position, length);
            return false;
        }
        
        _target = target;
        return true;
    }
    
    private bool IsKnownField(string name)
    {
        var dot = name.IndexOf('.');
        var plain = dot > 0 ? name[(dot + 1)..] : name;
        return plain.Equals("type", StringComparison.OrdinalIgnoreCase) || SearchSchemas.TryGetKind(plain, _options, out _);
    }
    
    private void Fail(string key, int position, int length, params string[] args)
    {
        _failed = true;
        _errors.Add(new SearchError(key, position, length, args));
    }
    
    private SearchToken? Peek(int offset = 0)
    {
        return _index + offset < _tokens.Count ? _tokens[_index + offset] : null;
    }
    
    private SearchToken Next()
    {
        return _tokens[_index++];
    }
    
    private static bool IsKeyword(SearchToken? token, string keyword)
    {
        return token is { Kind: SearchTokenKind.Word, IsValue: false } 
               && string.Equals(token.Text, keyword, StringComparison.Ordinal);
    }
    
    private static SearchOperator ToOperator(string text)
    {
        return text switch
        {
            "=" => SearchOperator.Equal,
            ">" => SearchOperator.Greater,
            ">=" => SearchOperator.GreaterOrEqual,
            "<" => SearchOperator.Less,
            "<=" => SearchOperator.LessOrEqual,
            _ => SearchOperator.Contains
        };
    }
    
    private static SearchNodeBase? Combine(List<SearchNodeBase> children, bool isAnd)
    {
        if (children.Count == 0)
        {
            return null;
        }
        
        if (children.Count == 1)
        {
            return children[0];
        }
        
        if (isAnd)
        {
            return new AndNode(children);
        }
        
        // otherwise the children are joined with OR
        return new OrNode(children);
    }
}
