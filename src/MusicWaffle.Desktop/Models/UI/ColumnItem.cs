using System.Text.Json.Serialization;
using Avalonia.Controls;
using MusicWaffle.Desktop.Converters.Json;
using MusicWaffle.Desktop.Models.Player;
using MusicWaffle.Localization;

namespace MusicWaffle.Desktop.Models.UI;

internal class ColumnItem
{
    [JsonIgnore]
    public string Header => LocalizationManager.Instance[Target switch
    {
        // some items need special handling: one key can mean different things under different NavigationTarget values.
        // List only the exceptions here, not everything
        NavigationTarget.OnlineRadio when Key == nameof(Track.Data.SubTitle) => $"Common_{nameof(Track.Data.Genre)}",
        _ => $"Common_{Key}"
    }];
    
    public string Key { get; init; } // init makes the property read-only after the object is initialized
    
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public NavigationTarget Target { get; init; }
    
    [JsonConverter(typeof(DataGridLengthJsonConverter))]
    public DataGridLength Width { get; set; }
    
    [JsonConstructor]
    public ColumnItem(NavigationTarget target, string key, DataGridLength width)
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