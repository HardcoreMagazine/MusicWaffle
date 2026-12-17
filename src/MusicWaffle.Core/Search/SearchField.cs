using MusicWaffle.Core.Search.Models;

namespace MusicWaffle.Core.Search;

/// <summary>
/// One searchable field of a target. Built with the static factory methods
/// </summary>
public class SearchField<T>
{
    public string Name { get; }
    
    public SearchFieldKind Kind { get; }
    
    /// <summary>
    /// Other English names that work the same (name, url)
    /// </summary>
    public IReadOnlyList<string> Aliases { get; }
    
    /// <summary>
    /// A sample value for error messages
    /// </summary>
    public string Example { get; }
    
    /// <summary>
    /// Unit that may follow a whole number (kbps)
    /// </summary>
    public string? Unit { get; }
    
    public double? Min { get; }
    
    public double? Max { get; }
    
    public Func<T, string?>? GetText { get; }
    
    public Func<T, double?>? GetNumber { get; }
    
    public Func<T, DateTime?>? GetDate { get; }
    
    public Func<T, bool>? GetFlag { get; }
    
    public IReadOnlyDictionary<string, Func<T, bool>>? FlagValues { get; }
    
    /// <summary>
    /// Turns a typed value into the form the stored text is searched in (see SearchLyrics).
    /// Null: the value is used as typed
    /// </summary>
    public Func<string, string>? ConvertValue { get; private set; }
    
    private SearchField
    (
        string name,
        SearchFieldKind kind,
        string[]? aliases,
        string example,
        string? unit,
        double? min,
        double? max,
        Func<T, string?>? getText,
        Func<T, double?>? getNumber,
        Func<T, DateTime?>? getDate,
        Func<T, bool>? getFlag,
        IReadOnlyDictionary<string, Func<T, bool>>? flagValues
    )
    {
        Name = name;
        Kind = kind;
        Aliases = aliases ?? [];
        Example = example;
        Unit = unit;
        Min = min;
        Max = max;
        GetText = getText;
        GetNumber = getNumber;
        GetDate = getDate;
        GetFlag = getFlag;
        FlagValues = flagValues;
    }
    
    public static SearchField<T> Text(string name, Func<T, string?> get, params string[] aliases)
    {
        return new SearchField<T>(name, SearchFieldKind.Text, aliases, string.Empty, null, null, null, get, null, null, null, null);
    }
    
    public static SearchField<T> Whole(string name, Func<T, double?> get, string example, string? unit = null, double? min = null, double? max = null)
    {
        return new SearchField<T>(name, SearchFieldKind.Whole, null, example, unit, min, max, null, get, null, null, null);
    }
    
    public static SearchField<T> Frequency(string name, Func<T, double?> get)
    {
        return new SearchField<T>(name, SearchFieldKind.Frequency, null, "44.1", null, null, null, null, get, null, null, null);
    }
    
    public static SearchField<T> Duration(string name, Func<T, double?> get)
    {
        return new SearchField<T>(name, SearchFieldKind.Duration, null, "3:30", null, null, null, null, get, null, null, null);
    }
    
    public static SearchField<T> Size(string name, Func<T, double?> get)
    {
        return new SearchField<T>(name, SearchFieldKind.Size, null, "10mb", null, null, null, null, get, null, null, null);
    }
    
    public static SearchField<T> Date(string name, Func<T, DateTime?> get)
    {
        return new SearchField<T>(name, SearchFieldKind.Date, null, "2026-11-16", null, null, null, null, null, get, null, null);
    }
    
    public static SearchField<T> YesNo(string name, Func<T, bool> get)
    {
        return new SearchField<T>(name, SearchFieldKind.YesNo, null, "yes", null, null, null, null, null, null, get, null);
    }
    
    public static SearchField<T> Flag(string name, IReadOnlyDictionary<string, Func<T, bool>> values)
    {
        return new SearchField<T>(name, SearchFieldKind.Flag, null, string.Empty, null, null, null, null, null, null, null, values);
    }
    
    /// <summary>
    /// Sets how a typed value is converted before it is compared with the text of this field
    /// </summary>
    public SearchField<T> WithValueConverter(Func<string, string> convert)
    {
        ConvertValue = convert;
        return this;
    }
}
