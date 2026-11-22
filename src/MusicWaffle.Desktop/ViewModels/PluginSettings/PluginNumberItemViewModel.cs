using System;
using CommunityToolkit.Mvvm.ComponentModel;
using MusicWaffle.Desktop.Services.Plugins;
using MusicWaffle.Plugins.Models;

namespace MusicWaffle.Desktop.ViewModels.PluginSettings;

internal sealed partial class PluginNumberItemViewModel : PluginValueItemViewModel
{
    public decimal Minimum { get; }
    public decimal Maximum { get; }
    public decimal Step { get; }
    
    /// <summary>
    /// The format of the number box: "0" or "0.00" (the plugin says how many decimals it needs)
    /// </summary>
    public string Format { get; }
    
    // the box holds an empty value while the user retypes the number: nothing is written then
    [ObservableProperty] private decimal? _value;
    
    private readonly double _default;
    
    public PluginNumberItemViewModel(NumberSetting item, PluginSettingsService settings) : base(item, settings)
    {
        Minimum = ToDecimal(item.Minimum);
        Maximum = ToDecimal(item.Maximum);
        Step = item.Step > 0d ? ToDecimal(item.Step) : 1m;
        Format = item.Decimals > 0 ? "0." + new string('0', Math.Min(item.Decimals, 10)) : "0";
        _default = item.Default;
        Reload();
    }
    
    partial void OnValueChanged(decimal? value)
    {
        if (!IsReloading && value != null)
        {
            Settings.Set(Key, (double)value.Value);
        }
    }
    
    protected override void ReadValue()
    {
        Value = ToDecimal(Settings.Get(Key, _default));
    }
    
    // "double.MinValue" (no limit) does not fit into a decimal
    private static decimal ToDecimal(double value)
    {
        if (double.IsNaN(value))
        {
            return 0m;
        }
        if (value <= (double)decimal.MinValue)
        {
            return decimal.MinValue;
        }
        if (value >= (double)decimal.MaxValue)
        {
            return decimal.MaxValue;
        }
        return (decimal)value;
    }
}
