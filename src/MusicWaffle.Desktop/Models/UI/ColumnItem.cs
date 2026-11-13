using System.Text.Json.Serialization;
using Avalonia.Controls;
using MusicWaffle.Desktop.Converters;
using MusicWaffle.Desktop.Converters.Json;
using MusicWaffle.Desktop.Models.Player;
using MusicWaffle.Localization;

namespace MusicWaffle.Desktop.Models.UI;

internal class ColumnItem
{
    public string Key { get; init; } // 'init' locks setter after object initialization, making object read-only
    [JsonConverter(typeof(DataGridLengthJsonConverter))] public DataGridLength Width { get; set; }
    [JsonConverter(typeof(JsonStringEnumConverter))] public NavigationTarget Target { get; init; }
    [JsonIgnore] public string Header => LocalizationManager.Instance[(Target, Key) switch
    {
        // certain items require special handling - one key can mean different things under different 'NavigationTarget'
        // note: write only exceptions here, not 'everything'
        (NavigationTarget.OnlineRadio, nameof(Track.Data.SubTitle)) => $"Common_{nameof(Track.Data.Genre)}",
        _ => $"Common_{Key}"
    }];
    
    [JsonConstructor] public ColumnItem(NavigationTarget target, string key, DataGridLength width)
    {
        Target = target;
        Key = key;
        Width = width;
    }
    
    public ColumnItem(NavigationTarget target, string key)
    {
        Target = target;
        Key = key;
        Width = new DataGridLength(1, DataGridLengthUnitType.Star);
    }
}