using System.Collections.Generic;
using System.Text.Json.Serialization;
using Avalonia.Input;
using CommunityToolkit.Mvvm.ComponentModel;

namespace MusicWaffle.Desktop.Models.Settings;

internal partial class HotkeyBinding : ObservableObject
{
    [JsonIgnore]
    public string DisplayText => !string.IsNullOrEmpty(TransitionText) 
        ? TransitionText 
        : Sequence.Count > 0 ? string.Join(" + ", Sequence) : string.Empty;
    
    public HotkeyAction Action { get; set; }
    
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DisplayText))]
    private List<Key> _sequence = [];
    
    [property: JsonIgnore]
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DisplayText))]
    private string? _transitionText = null;
    
    public HotkeyBinding(HotkeyAction action, List<Key> sequence)
    {
        Action = action;
        Sequence = sequence;
    }
}