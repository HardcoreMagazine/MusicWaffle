using MusicWaffle.Core.Search.Models;

namespace MusicWaffle.Core.Search;

/// <summary>
/// Everything a search needs to know about one target: its fields, and which text fields
/// (and year) a plain word is looked for in
/// </summary>
public class SearchSchema<T>
{
    public SearchTarget Target { get; }
    
    public IReadOnlyList<SearchField<T>> Fields { get; }
    
    /// <summary>
    /// Text fields that a plain word is looked for in
    /// </summary>
    public IReadOnlyList<Func<T, string?>> WordFields { get; }
    
    /// <summary>
    /// A plain 4-digit number is also compared to this (the year). Null when the target has none
    /// </summary>
    public Func<T, double?>? WordYear { get; }
    
    private readonly Dictionary<string, SearchField<T>> _byName = new(StringComparer.OrdinalIgnoreCase);
    
    public SearchSchema(SearchTarget target, IReadOnlyList<SearchField<T>> fields, 
        IReadOnlyList<Func<T, string?>> wordFields, Func<T, double?>? wordYear = null)
    {
        Target = target;
        Fields = fields;
        WordFields = wordFields;
        WordYear = wordYear;
        
        foreach (var field in fields)
        {
            _byName[field.Name] = field;
            foreach (var alias in field.Aliases)
            {
                _byName[alias] = field;
            }
        }
    }
    
    /// <summary>
    /// Finds a field by its English name, an English alias, or a localized name from the options.
    /// Names are compared without culture, so "ARTIST" works in every locale
    /// </summary>
    public SearchField<T>? Find(string name, SearchOptions options)
    {
        var english = options.FieldAliases.TryGetValue(name, out var mapped) ? mapped : name;
        return _byName.GetValueOrDefault(english);
    }
    
    /// <summary>
    /// Every name the user can type for this target (English names, aliases and localized names)
    /// </summary>
    public IEnumerable<string> GetNames(SearchOptions options)
    {
        var names = _byName.Keys.AsEnumerable();
        var localized = options.FieldAliases
            .Where(x => _byName.ContainsKey(x.Value)).Select(x => x.Key);
        return names.Concat(localized);
    }
}
