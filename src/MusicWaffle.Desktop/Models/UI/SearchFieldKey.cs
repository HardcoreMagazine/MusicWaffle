namespace MusicWaffle.Desktop.Models.UI;

/// <summary>
/// An English field name of the search language and the localization key of its column header
/// </summary>
internal sealed class SearchFieldKey
{
    public string Field { get; }
    public string Key { get; }
    
    public SearchFieldKey(string field, string key)
    {
        Field = field;
        Key = key;
    }
}