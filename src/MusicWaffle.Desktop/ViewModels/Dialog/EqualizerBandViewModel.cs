using System;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;

namespace MusicWaffle.Desktop.ViewModels.Dialog;

/// <summary>
/// One slider of the equalizer
/// </summary>
internal partial class EqualizerBandViewModel : ViewModelBase
{
    public string Label { get; }
    public string GainText => FormatGain(Gain);
    
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(GainText))]
    private double _gain;
    
    private readonly Action _changed;
    
    public EqualizerBandViewModel(float frequency, Action changed)
    {
        Label = frequency >= 1000f ? $"{frequency / 1000f:0.#}K" : $"{frequency:0}";
        _changed = changed;
    }
    
    partial void OnGainChanged(double value)
    {
        _changed();
    }
    
    /// <summary>
    /// Decibels with a sign: +3.5, -2, 0
    /// </summary>
    public static string FormatGain(double value)
    {
        return value.ToString("+0.#;-0.#;0", CultureInfo.CurrentCulture);
    }
}
