using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MusicWaffle.Core.Search;
using MusicWaffle.Core.Search.Models;
using MusicWaffle.Core.Search.Models.Builder;
using MusicWaffle.Desktop.Models.UI;
using MusicWaffle.Localization;

namespace MusicWaffle.Desktop.ViewModels.Dialog;

/// <summary>
/// One row of the query builder: [AND/OR] [NOT] [field] [condition] [value]. Writes its part of the query text
/// </summary>
internal partial class SearchConditionViewModel : ViewModelBase
{
    public event Action? Changed;
    public bool ShowTextCondition => Field is { Name: not null, Kind: SearchFieldKind.Text };
    public bool ShowNumberCondition => Field.Kind is SearchFieldKind.Whole or SearchFieldKind.Frequency 
        or SearchFieldKind.Duration or SearchFieldKind.Size or SearchFieldKind.Date;
    public bool ShowValue => Field.Kind != SearchFieldKind.YesNo;
    public bool ShowValue2 => ShowNumberCondition && NumberConditionIndex == (int)SearchNumberCondition.Between;
    /// <summary>
    /// Columns taken by the value box: its own, or all three of value, "–" and second value
    /// </summary>
    public int ValueColumnSpan => ShowValue2 ? 1 : 3;
    public bool ShowUnit => Field.Kind == SearchFieldKind.Size;
    public bool ShowYesNo => Field.Kind == SearchFieldKind.YesNo;
    public string Placeholder => Field.Example;
    public bool IsOr => JoinerIndex == 1;
    public string NotLabel => LocalizationManager.Instance[IsNot ? "Search_Not" : "Search_Matches"];
    public IReadOnlyList<string> FieldLabels { get; }
    
    // order of the labels = order of the enums (SearchTextCondition, SearchNumberCondition)
    public IReadOnlyList<string> TextConditionLabels { get; }
    public IReadOnlyList<string> NumberConditionLabels { get; }
    public IReadOnlyList<string> UnitLabels { get; } = ["B", "KB", "MB", "GB"];
    public IReadOnlyList<string> YesNoLabels { get; }
    public IReadOnlyList<string> JoinerLabels { get; }
    public IRelayCommand RemoveCommand { get; }
    
    [ObservableProperty] private int _fieldIndex = 0;
    [ObservableProperty] private int _textConditionIndex = 0;
    [ObservableProperty] private int _numberConditionIndex = 0;
    [ObservableProperty] private string _value = string.Empty;
    [ObservableProperty] private string _value2 = string.Empty;
    [ObservableProperty] private int _unitIndex = 2;
    [ObservableProperty] private int _yesNoIndex = 0;
    [ObservableProperty] private bool _isNot = false;
    [ObservableProperty] private int _joinerIndex = 0;
    [ObservableProperty] private bool _isFirst = false;
    
    private static readonly string[] Units = ["b", "kb", "mb", "gb"];
    
    private SearchBuilderField Field => _fields[Math.Clamp(FieldIndex, 0, _fields.Count - 1)];
    
    /// <summary>
    /// Properties that change the written text (the rest only change what the row shows)
    /// </summary>
    private static readonly HashSet<string> TextProperties =
    [
        nameof(FieldIndex), 
        nameof(TextConditionIndex), 
        nameof(NumberConditionIndex), 
        nameof(Value), 
        nameof(Value2), 
        nameof(UnitIndex), 
        nameof(YesNoIndex), 
        nameof(IsNot), 
        nameof(JoinerIndex)
    ];
    
    private readonly IReadOnlyList<SearchBuilderField> _fields;
    private bool _resetting = false;
    
    public SearchConditionViewModel(IReadOnlyList<SearchBuilderField> fields, Action<SearchConditionViewModel> remove)
    {
        var loc = LocalizationManager.Instance;
        
        _fields = fields;
        FieldLabels = fields.Select(x => x.Label).ToList();
        TextConditionLabels =
        [
            loc["Search_Cond_Contains"], 
            loc["Search_Cond_Is"], 
            loc["Search_Cond_StartsWith"], 
            loc["Search_Cond_EndsWith"]
        ];
        NumberConditionLabels =
        [
            loc["Search_Cond_Is"], 
            loc["Search_Cond_GreaterThan"], 
            loc["Search_Cond_AtLeast"], 
            loc["Search_Cond_LessThan"], 
            loc["Search_Cond_AtMost"], 
            loc["Search_Cond_Between"]
        ];
        YesNoLabels = [loc["Search_Yes"], loc["Search_No"]];
        JoinerLabels = [loc["Search_Joiner_And"], loc["Search_Joiner_Or"]];
        RemoveCommand = new RelayCommand(() => remove(this));
    }
    
    partial void OnFieldIndexChanged(int value)
    {
        // a value typed for another field means nothing for this one
        _resetting = true;
        TextConditionIndex = 0;
        NumberConditionIndex = 0;
        UnitIndex = 2;
        YesNoIndex = 0;
        Value = string.Empty;
        Value2 = string.Empty;
        _resetting = false;
        
        OnPropertyChanged(nameof(ShowTextCondition));
        OnPropertyChanged(nameof(ShowNumberCondition));
        OnPropertyChanged(nameof(ShowValue));
        OnPropertyChanged(nameof(ShowValue2));
        OnPropertyChanged(nameof(ShowUnit));
        OnPropertyChanged(nameof(ShowYesNo));
        OnPropertyChanged(nameof(Placeholder));
    }
    
    partial void OnNumberConditionIndexChanged(int value)
    {
        OnPropertyChanged(nameof(ShowValue2));
    }
    
    partial void OnJoinerIndexChanged(int value)
    {
        OnPropertyChanged(nameof(IsOr));
    }
    
    partial void OnIsNotChanged(bool value)
    {
        OnPropertyChanged(nameof(NotLabel));
    }
    
    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        
        if (!_resetting && e.PropertyName != null && TextProperties.Contains(e.PropertyName))
        {
            Changed?.Invoke();
        }
    }
    
    /// <summary>
    /// This row as a piece of query text. Null while the row is not complete (no value yet)
    /// </summary>
    public string? ToQueryPart()
    {
        var field = Field;
        string? part;
        
        if (field.Name == null)
        {
            part = SearchQueryBuilder.AnyText(Value);
        }
        else
        {
            part = field.Kind switch
            {
                SearchFieldKind.Text => SearchQueryBuilder.Text(field.Name, (SearchTextCondition)Math.Max(0, TextConditionIndex), Value),
                SearchFieldKind.YesNo => SearchQueryBuilder.YesNo(field.Name, YesNoIndex == 0),
                _ => SearchQueryBuilder.Number(field.Name, field.Kind, (SearchNumberCondition)Math.Max(0, NumberConditionIndex), 
                    Value, Value2, Units[Math.Clamp(UnitIndex, 0, Units.Length - 1)])
            };
        }
        
        return part != null && IsNot ? SearchQueryBuilder.Not(part) : part;
    }
    
    [RelayCommand]
    private void ToggleNot()
    {
        IsNot = !IsNot;
    }
}
