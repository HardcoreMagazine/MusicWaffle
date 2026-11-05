using System.Text.Json.Serialization;
using Avalonia.Controls;
using MusicWaffle.Desktop.Converters;
using MusicWaffle.Localization;

namespace MusicWaffle.Desktop.Models.UI;

internal class ColumnItem
{
    public string Key { get; init; } // 'init' locks setter after object initialization, making object read-only
    [JsonConverter(typeof(DataGridLengthJsonConverter))] public DataGridLength Width { get; set; }
    [JsonIgnore] public string Header => LocalizationManager.Instance[$"Common_{Key}"];
    
    [JsonConstructor] public ColumnItem(string key, DataGridLength width)
    {
        Key = key;
        Width = width;
    }
    
    public ColumnItem(string key, DataGridLength? width = null)
    {
        Key = key;
        Width = width ?? new DataGridLength(1, DataGridLengthUnitType.Star);
    }
}