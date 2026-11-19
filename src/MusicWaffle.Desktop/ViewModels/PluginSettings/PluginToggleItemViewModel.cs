using CommunityToolkit.Mvvm.ComponentModel;
using MusicWaffle.Desktop.Services.Plugins;
using MusicWaffle.Plugins.Models;

namespace MusicWaffle.Desktop.ViewModels.PluginSettings;

internal sealed partial class PluginToggleItemViewModel : PluginValueItemViewModel
{
    [ObservableProperty] private bool _value;
    
    private readonly bool _default;
    
    public PluginToggleItemViewModel(ToggleSetting item, PluginSettingsService settings) : base(item, settings)
    {
        _default = item.Default;
        Reload();
    }
    
    partial void OnValueChanged(bool value)
    {
        if (!IsReloading)
        {
            Settings.Set(Key, value);
        }
    }
    
    protected override void ReadValue()
    {
        Value = Settings.Get(Key, _default);
    }
}
