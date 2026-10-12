using System.Collections.Generic;
using Avalonia.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using Newtonsoft.Json;

namespace MusicWaffle.Desktop.Models.Settings;

internal partial class HotkeyBinding : ObservableObject
{
    public HotkeyAction Action { get; set; }
    
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DisplayText))]
    private List<Key> _sequence = [];
    
    [property: JsonIgnore]
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DisplayText))]
    private string? _transitionText = null;
    
    [JsonIgnore]
    public string DisplayText 
        => !string.IsNullOrEmpty(TransitionText) 
            ? TransitionText 
            : Sequence.Count > 0 ? string.Join<Key>(" + ", Sequence) : string.Empty;
    
    public HotkeyBinding(HotkeyAction action, List<Key> sequence)
    {
        Action = action;
        Sequence = sequence;
    }
}