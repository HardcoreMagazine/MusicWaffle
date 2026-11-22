using System.Collections.Generic;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using MusicWaffle.Desktop.Services.Plugins;
using MusicWaffle.Plugins.Models;

namespace MusicWaffle.Desktop.ViewModels.PluginSettings;

internal sealed partial class PluginChoiceItemViewModel : PluginValueItemViewModel
{
    public IReadOnlyList<SettingChoice> Choices { get; }
    
    [ObservableProperty] private SettingChoice? _selected;
    
    private readonly string _default;
    
    public PluginChoiceItemViewModel(ChoiceSetting item, PluginSettingsService settings) : base(item, settings)
    {
        Choices = item.Choices;
        _default = item.Default;
        Reload();
    }
    
    partial void OnSelectedChanged(SettingChoice? value)
    {
        if (!IsReloading && value != null)
        {
            Settings.Set(Key, value.Value);
        }
    }
    
    protected override void ReadValue()
    {
        var value = Settings.Get(Key, _default);
        
        // a stored value that is not offered (any more): the default, else the first
        Selected = Choices.FirstOrDefault(x => x.Value == value) 
                   ?? Choices.FirstOrDefault(x => x.Value == _default) 
                   ?? Choices.FirstOrDefault();
    }
}
