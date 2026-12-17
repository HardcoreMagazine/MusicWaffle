using MusicWaffle.Core.Search.Models;

namespace MusicWaffle.Desktop.Models.UI;

/// <summary>
/// A field the query builder can build a condition for
/// </summary>
internal class SearchBuilderField
{
    /// <summary>
    /// English field name as typed in the query. Null: any text (the plain-word search)
    /// </summary>
    public string? Name { get; }
    public SearchFieldKind Kind { get; }
    public string Label { get; }
    
    /// <summary>
    /// Sample value shown in the empty value box
    /// </summary>
    public string Example { get; }
    
    public SearchBuilderField(string? name, SearchFieldKind kind, string label, string example)
    {
        Name = name;
        Kind = kind;
        Label = label;
        Example = example;
    }
}
