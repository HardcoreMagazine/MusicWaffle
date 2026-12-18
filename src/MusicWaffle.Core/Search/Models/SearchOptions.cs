using System.Globalization;

namespace MusicWaffle.Core.Search.Models;

/// <summary>
/// Settings of one search: the culture that texts are compared by, and the localized field names
/// </summary>
public class SearchOptions
{
    /// <summary>
    /// Culture used to compare text (app locale, not the OS one)
    /// </summary>
    public CultureInfo Culture { get; }
    
    /// <summary>
    /// Localized field name (spaces removed) -> English field name
    /// </summary>
    public IReadOnlyDictionary<string, string> FieldAliases { get; }
    
    public SearchOptions(CultureInfo culture, IReadOnlyDictionary<string, string>? fieldAliases = null)
    {
        Culture = culture;
        FieldAliases = new Dictionary<string, string>(fieldAliases ?? new Dictionary<string, string>(), StringComparer.OrdinalIgnoreCase);
    }
}
