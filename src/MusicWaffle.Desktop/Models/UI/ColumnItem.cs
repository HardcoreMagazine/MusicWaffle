using Avalonia.Controls;
using MusicWaffle.Desktop.Converters;
using MusicWaffle.Localization;
using Newtonsoft.Json;

namespace MusicWaffle.Desktop.Models.UI;

internal class ColumnItem
{
    public string Key { get; init; } // 'init' locks setter after object initialization, making object read-only
    
    [JsonConverter(typeof(GridLengthJsonConverter))]
    public GridLength Width { get; set; } = new GridLength(1, GridUnitType.Star);
    
    [JsonIgnore]
    public string Header => LocalizationManager.Instance[$"Common_{Key}"];
    
    [JsonConstructor]
    public ColumnItem(string key, GridLength width)
    {
        Key = key;
        Width = width;
    }
    
    public ColumnItem(string key)
    {
        Key = key;
    }
}