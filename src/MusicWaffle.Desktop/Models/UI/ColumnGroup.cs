using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Text.Json.Serialization;
using CommunityToolkit.Mvvm.ComponentModel;

namespace MusicWaffle.Desktop.Models.UI;

internal partial class ColumnGroup : ObservableObject
{
    [JsonConverter(typeof(JsonStringEnumConverter))] // store values in names, not in indexes
    public NavigationTarget Target { get; init; }
    
    [JsonIgnore]
    public int SortColumnIndex => Math.Max(0, Displayed.FindIndex(x => x.Key == SortColumnKey));
    
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SortColumnIndex))]
    private string? _sortColumnKey;
    
    [ObservableProperty]
    private ListSortDirection _sortDirection;
    
    [ObservableProperty]
    private List<ColumnItem> _available = [];
    
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SortColumnIndex))]
    private List<ColumnItem> _displayed = [];
    
    public ColumnGroup(NavigationTarget target, string? sortColumnKey = null, ListSortDirection sortDirection = ListSortDirection.Ascending)
    {
        Target = target;
        SortColumnKey = sortColumnKey;
        SortDirection = sortDirection;
    }
}