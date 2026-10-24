using System.Text.Json.Serialization;
using Avalonia.Controls;
using MusicWaffle.Localization;

namespace MusicWaffle.Desktop.Models.UI;

internal class ColumnItem
{
    public string Key { get; init; } // 'init' locks setter after object initialization, making object read-only
    public GridLength Width { get; set; } = new GridLength(1, GridUnitType.Star);
    
    [JsonIgnore] public string Header => LocalizationManager.Instance[$"Common_{Key}"];
    
    [JsonConstructor] public ColumnItem(string key, GridLength width)
    {
        Key = key;
        Width = width;
    }
    
    public ColumnItem(string key)
    {
        Key = key;
    }
}