using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MusicWaffle.Desktop.Services.Plugins;
using MusicWaffle.Plugins.Models;

namespace MusicWaffle.Desktop.ViewModels.PluginSettings;

/// <summary>
/// A button of a settings page: it runs the action of the plugin; it is disabled until the action ends
/// </summary>
internal sealed partial class PluginButtonItemViewModel : PluginSettingItemViewModel
{
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RunCommand))]
    private bool _isBusy;
    
    private readonly ButtonSetting _item;
    private readonly PluginSettingsService _settings;
    
    public PluginButtonItemViewModel(ButtonSetting item, PluginSettingsService settings) : base(item)
    {
        _item = item;
        _settings = settings;
    }
    
    [RelayCommand(CanExecute = nameof(CanRun))]
    private async Task Run()
    {
        IsBusy = true;
        try
        {
            await _settings.RunButtonAsync(_item);
        }
        finally
        {
            IsBusy = false;
        }
    }
    
    private bool CanRun() => !IsBusy;
}
