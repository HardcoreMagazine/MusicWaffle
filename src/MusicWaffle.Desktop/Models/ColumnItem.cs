using MusicWaffle.Localization;
using Newtonsoft.Json;

namespace MusicWaffle.Desktop.Models;

internal class ColumnItem
{
    public string Key { get; init; } // 'init' locks setter after object initialization, making object read-only
    
    [JsonIgnore]
    public string Header => LocalizationManager.Instance[Key];

    public ColumnItem(string key)
    {
        Key = key;
    }
}