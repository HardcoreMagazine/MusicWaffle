using MusicWaffle.Core.Search.Models;
using MusicWaffle.Core.Search.Models.Nodes;

namespace MusicWaffle.Core.Search;

/// <summary>
/// Checks a parsed search against the fields of one target and turns it into a query that can run.
/// All mistakes found are returned together, never thrown
/// </summary>
internal class SearchCompiler<T>
{
    private const double FrequencyTolerance = 0.0005;
    
    private readonly SearchSchema<T> _schema;
    private readonly SearchOptions _options;
    private readonly SearchTextMatcher _matcher;
    private readonly List<SearchError> _errors = [];
    
    private SearchCompiler(SearchSchema<T> schema, SearchOptions options)
    {
        _schema = schema;
        _options = options;
        _matcher = new SearchTextMatcher(options.Culture);
    }
    
    public static SearchQuery<T> Compile(ParsedSearch parsed, SearchSchema<T> schema, SearchOptions options)
    {
        if (!parsed.IsValid)
        {
            return new SearchQuery<T>(schema.Target, parsed.Errors, true, null);
        }
        
        var compiler = new SearchCompiler<T>(schema, options);
        var match = parsed.Root == null 
            ? null 
            : compiler.CompileNode(parsed.Root);
        var isEmpty = parsed.Root == null 
                      && parsed.Target == null;
        
        return new SearchQuery<T>(schema.Target, compiler._errors, isEmpty, match);
    }
    
    private Func<T, bool>? CompileNode(SearchNodeBase node)
    {
        switch (node)
        {
            case AndNode and:
                var all = CompileChildren(and.Children);
                return all == null ? null : item =>
                {
                    foreach (var check in all)
                    {
                        if (!check(item))
                        {
                            return false;
                        }
                    }
                    return true;
                };
            case OrNode or:
                var any = CompileChildren(or.Children);
                return any == null ? null : item =>
                {
                    foreach (var check in any)
                    {
                        if (check(item))
                        {
                            return true;
                        }
                    }
                    return false; 
                };
            case NotNode not:
                var inner = CompileNode(not.Operand);
                return inner == null 
                    ? null 
                    : item => !inner(item);
            case WordNode word:
                return CompileWord(word);
            case FilterNode filter:
                return CompileFilter(filter);
            default:
                return null;
        }
    }
    
    /// <summary>
    /// Compiles every child (so all mistakes are found). Null when any of them failed
    /// </summary>
    private List<Func<T, bool>>? CompileChildren(IReadOnlyList<SearchNodeBase> children)
    {
        var checks = new List<Func<T, bool>>(children.Count);
        var failed = false;
        
        foreach (var child in children)
        {
            var check = CompileNode(child);
            if (check == null)
            {
                failed = true;
            }
            else
            {
                checks.Add(check);
            }
        }
        
        return failed ? null : checks;
    }
    
    private Func<T, bool> CompileWord(WordNode word)
    {
        var text = word.Text;
        Func<string?, bool> test;
        if (!word.IsQuoted && SearchPattern.HasWildcard(text))
        {
            var pattern = SearchPattern.Parse(text, true);
            test = value => _matcher.Matches(value, pattern);
        }
        else
        {
            test = value => _matcher.Contains(value, text);
        }
        
        // a plain 4-digit number is also a year
        double? year = null;
        if (!word.IsQuoted && _schema.WordYear != null && text.Length == 4 && text.All(char.IsAsciiDigit))
        {
            year = double.Parse(text);
        }
        
        var fields = _schema.WordFields;
        var yearOf = _schema.WordYear;
        return item =>
        {
            foreach (var field in fields)
            {
                if (test(field(item)))
                {
                    return true;
                }
            }
            return year.HasValue && yearOf!(item) == year;
        };
    }
    
    private Func<T, bool>? CompileFilter(FilterNode filter)
    {
        var field = _schema.Find(filter.Name, _options);
        if (field == null)
        {
            AddNameError(filter);
            return null;
        }
        
        return field.Kind switch
        {
            SearchFieldKind.Text => CompileText(filter, field),
            SearchFieldKind.Date => CompileDate(filter, field),
            SearchFieldKind.YesNo => CompileYesNo(filter, field),
            SearchFieldKind.Flag => CompileFlag(filter, field),
            _ => CompileNumber(filter, field)
        };
    }
    
    private Func<T, bool>? CompileText(FilterNode filter, SearchField<T> field)
    {
        var get = field.GetText!;
        var value = filter.Value;
        
        if (filter.Operator is SearchOperator.Greater or SearchOperator.GreaterOrEqual or SearchOperator.Less or SearchOperator.LessOrEqual)
        {
            AddError(filter, "Search_Error_OperatorNotAllowed", field.Name);
            return null;
        }
        
        if (value.Length == 0 && filter.IsQuoted)
        {
            return item => string.IsNullOrWhiteSpace(get(item)); // artist:"" means the field is empty
        }
        
        // wildcards: typed ones match the whole value, and so does LIKE, quoted or not
        var isLike = filter.Operator == SearchOperator.Like;
        if (isLike || (!filter.IsQuoted && SearchPattern.HasWildcard(value)))
        {
            var pattern = SearchPattern.Parse(value, false);
            if (field.ConvertValue != null)
            {
                pattern = pattern.ConvertLiterals(field.ConvertValue);
            }
            return item => _matcher.Matches(get(item), pattern);
        }
        
        if (field.ConvertValue != null)
        {
            value = field.ConvertValue(value);
            if (value.Length == 0)
            {
                return _ => false; // only punctuation was typed: there is nothing to look for
            }
        }
        
        if (filter.Operator == SearchOperator.Equal)
        {
            return item => _matcher.IsEqual(get(item), value);
        }
        
        // the ':' operator is the default: the text contains the value
        return item => _matcher.Contains(get(item), value);
    }
    
    private Func<T, bool>? CompileNumber(FilterNode filter, SearchField<T> field)
    {
        var get = field.GetNumber!;
        
        if (!filter.IsQuoted && SearchPattern.HasWildcard(filter.Value))
        {
            AddError(filter, "Search_Error_WildcardNotAllowed", field.Name);
            return null;
        }
        
        if (filter.Operator == SearchOperator.Like)
        {
            AddError(filter, "Search_Error_OperatorNotAllowed", field.Name);
            return null;
        }
        
        if (filter.Value.Length == 0 && filter.IsQuoted)
        {
            return item => get(item) == null; // year:"" means no value
        }
        
        if (!TrySplitRange(filter, out var low, out var high, out var isRange))
        {
            return null;
        }
        
        if (!TryParseNumber(filter, field, low, out var a))
        {
            return null;
        }
        
        var upper = a;
        if (isRange && !TryParseNumber(filter, field, high!, out upper))
        {
            return null;
        }
        
        if (isRange && a > upper)
        {
            ReportReversed(filter);
            return null;
        }
        if (!IsWithinBounds(filter, field, a, upper, isRange))
        {
            return null;
        }
        
        var tolerance = field.Kind == SearchFieldKind.Frequency ? FrequencyTolerance : 0d;
        var op = filter.Operator;
        
        if (isRange)
        {
            return item => get(item) is { } v && v >= a - tolerance && v <= upper + tolerance;
        }
        
        return op switch
        {
            SearchOperator.Greater => item => get(item) is { } v && v > a,
            SearchOperator.GreaterOrEqual => item => get(item) is { } v && v >= a - tolerance,
            SearchOperator.Less => item => get(item) is { } v && v < a,
            SearchOperator.LessOrEqual => item => get(item) is { } v && v <= a + tolerance,
            _ => item => get(item) is { } v && Math.Abs(v - a) <= tolerance
        };
    }
    
    private Func<T, bool>? CompileDate(FilterNode filter, SearchField<T> field)
    {
        var get = field.GetDate!;
        
        if (!filter.IsQuoted && SearchPattern.HasWildcard(filter.Value))
        {
            AddError(filter, "Search_Error_WildcardNotAllowed", field.Name);
            return null;
        }
        
        if (filter.Operator == SearchOperator.Like)
        {
            AddError(filter, "Search_Error_OperatorNotAllowed", field.Name);
            return null;
        }
        
        if (filter.Value.Length == 0 && filter.IsQuoted)
        {
            return item => get(item) == null; // lastplayed:"" means never played
        }
        
        if (!TrySplitRange(filter, out var low, out var high, out var isRange))
        {
            return null;
        }
        
        if (!TryParseDate(filter, field, low, out var startA, out var endA))
        {
            return null;
        }
        
        if (isRange)
        {
            if (!TryParseDate(filter, field, high!, out var startB, out var endB))
            {
                return null;
            }
            
            if (startA > startB)
            {
                ReportReversed(filter);
                return null;
            }
            
            return item => get(item) is { } d 
                           && d >= startA 
                           && d < endB;
        }
        
        // a typed date is a whole period (a year, a month, a day): '>' is after all of it, '<=' is up to its end
        return filter.Operator switch
        {
            SearchOperator.Greater => item => get(item) is { } d 
                                              && d >= endA,
            SearchOperator.GreaterOrEqual => item => get(item) is { } d 
                                                     && d >= startA,
            SearchOperator.Less => item => get(item) is { } d 
                                           && d < startA,
            SearchOperator.LessOrEqual => item => get(item) is { } d 
                                                  && d < endA,
            _ => item => get(item) is { } d 
                         && d >= startA 
                         && d < endA
        };
    }
    
    private Func<T, bool>? CompileYesNo(FilterNode filter, SearchField<T> field)
    {
        var get = field.GetFlag!;
        
        if (filter.Operator is not (SearchOperator.Contains or SearchOperator.Equal))
        {
            AddError(filter, "Search_Error_OperatorNotAllowed", field.Name);
            return null;
        }
        
        if (filter.Value.Equals("yes", StringComparison.OrdinalIgnoreCase))
        {
            return item => get(item);
        }
        
        if (filter.Value.Equals("no", StringComparison.OrdinalIgnoreCase))
        {
            return item => !get(item);
        }
        
        AddError(filter, "Search_Error_NeedsYesNo", field.Name);
        return null;
    }
    
    private Func<T, bool>? CompileFlag(FilterNode filter, SearchField<T> field)
    {
        if (filter.Operator is not (SearchOperator.Contains or SearchOperator.Equal))
        {
            AddError(filter, "Search_Error_OperatorNotAllowed", field.Name);
            return null;
        }
        
        if (field.FlagValues!.TryGetValue(filter.Value, out var check))
        {
            return check;
        }
        
        AddError(filter, "Search_Error_FlagValue", string.Join(", ", field.FlagValues.Keys.Select(x => $"{field.Name}:{x}")));
        return null;
    }
    
    /// <summary>
    /// "1980..1989" -> low and high. A single value has no high
    /// </summary>
    private bool TrySplitRange(FilterNode filter, out string low, out string? high, out bool isRange)
    {
        var dots = filter.Value.IndexOf("..", StringComparison.Ordinal);
        low = filter.Value;
        high = null;
        isRange = dots >= 0;
        
        if (!isRange)
        {
            return true;
        }
        
        low = filter.Value[..dots].Trim();
        high = filter.Value[(dots + 2)..].Trim();
        
        if (filter.Operator is not (SearchOperator.Contains or SearchOperator.Equal))
        {
            AddError(filter, "Search_Error_RangeOperator", filter.Name);
            return false;
        }
        
        if (low.Length == 0 || high.Length == 0)
        {
            AddError(filter, "Search_Error_RangeIncomplete", filter.Name);
            return false;
        }
        
        return true;
    }
    
    private bool TryParseNumber(FilterNode filter, SearchField<T> field, string text, out double value)
    {
        var ok = field.Kind switch
        {
            SearchFieldKind.Whole => SearchValueParser.TryParseWhole(text, field.Unit, out value),
            SearchFieldKind.Frequency => SearchValueParser.TryParseFrequency(text, out value),
            SearchFieldKind.Size => SearchValueParser.TryParseSize(text, out value),
            _ => SearchValueParser.TryParseDuration(text, out value)
        };
        
        if (!ok)
        {
            var key = field.Kind switch
            {
                SearchFieldKind.Whole => "Search_Error_NeedsWhole",
                SearchFieldKind.Frequency => "Search_Error_NeedsFrequency",
                SearchFieldKind.Size => "Search_Error_NeedsSize",
                _ => "Search_Error_NeedsDuration"
            };
            AddError(filter, key, $"{field.Name}:{field.Example}");
        }
        
        return ok;
    }
    
    private bool TryParseDate(FilterNode filter, SearchField<T> field, string text, out DateTime start, out DateTime end)
    {
        var status = SearchValueParser.TryParseDate(text, out start, out end);
        if (status != SearchValueStatus.Ok)
        {
            var errKey = status == SearchValueStatus.BadFormat ? "Search_Error_NeedsDate" : "Search_Error_InvalidDate";
            var args = status == SearchValueStatus.BadFormat ? $"{field.Name}:{field.Example}" : text;
            AddError(filter, errKey, args);
        }
        return status == SearchValueStatus.Ok;
    }
    
    /// <summary>
    /// Fields with limits (rating is 0 to 5) refuse values outside them, and comparisons that can never match
    /// (rating>5, rating<0)
    /// </summary>
    private bool IsWithinBounds(FilterNode filter, SearchField<T> field, double low, double high, bool isRange)
    {
        var op = filter.Operator;
        var tooLow = field.Min.HasValue && (low < field.Min.Value || (!isRange && op == SearchOperator.Less && low <= field.Min.Value));
        var tooHigh = field.Max.HasValue && (high > field.Max.Value || (!isRange && op == SearchOperator.Greater && high >= field.Max.Value));
        
        if (tooLow || tooHigh)
        {
            AddError(filter, "Search_Error_OutOfRange", AllowedRange(field));
            return false;
        }
        return true;
    }
    
    /// <summary>
    /// The allowed values of a field written in the search language (rating:0..5)
    /// </summary>
    private static string AllowedRange(SearchField<T> field)
    {
        if (field.Min.HasValue && field.Max.HasValue)
        {
            return $"{field.Name}:{field.Min.Value}..{field.Max.Value}";
        }
        return field.Min.HasValue ? $"{field.Name}>={field.Min.Value}" : $"{field.Name}<={field.Max!.Value}";
    }
    
    private void ReportReversed(FilterNode filter)
    {
        AddError(filter, "Search_Error_RangeReversed", filter.Name);
    }
    
    /// <summary>
    /// Unknown name: a field other targets have ("Stations have no 'bitrate'"), or a typo (with a suggestion)
    /// </summary>
    private void AddNameError(FilterNode filter)
    {
        if (SearchSchemas.TryGetKind(filter.Name, _options, out _))
        {
            AddError(filter, "Search_Error_FieldNotForTarget", filter.Name);
            return;
        }
        
        var typed = filter.Name.ToLowerInvariant();
        var suggestion = _schema.GetNames(_options)
            .Where(name => Distance(name.ToLowerInvariant(), typed) <= (name.Length <= 4 ? 1 : 2))
            .OrderBy(name => Distance(name.ToLowerInvariant(), typed))
            .FirstOrDefault();
        
        if (suggestion != null)
        {
            AddError(filter, "Search_Error_UnknownFieldSuggest", suggestion);
        }
        else
        {
            AddError(filter, "Search_Error_UnknownField", filter.Name);
        }
    }
    
    private void AddError(FilterNode filter, string key, params string[] args)
    {
        _errors.Add(new SearchError(key, filter.Position, filter.Length, args));
    }
    
    /// <summary>
    /// Number of single-character edits between two words
    /// </summary>
    private static int Distance(string a, string b)
    {
        var previous = new int[b.Length + 1];
        var current = new int[b.Length + 1];
        for (var j = 0; j <= b.Length; j++)
        {
            previous[j] = j;
        }
        
        for (var i = 1; i <= a.Length; i++)
        {
            current[0] = i;
            for (var j = 1; j <= b.Length; j++)
            {
                var cost = a[i - 1] == b[j - 1] ? 0 : 1;
                current[j] = Math.Min(Math.Min(current[j - 1] + 1, previous[j] + 1), previous[j - 1] + cost);
            }
            var spare = previous;
            previous = current;
            current = spare;
        }
        
        return previous[b.Length];
    }
}
