using CommunityToolkit.Mvvm.ComponentModel;
using MusicWaffle.Desktop.Services.Plugins;
using MusicWaffle.Plugins.Models;

namespace MusicWaffle.Desktop.ViewModels.PluginSettings;

/// <summary>
/// A folder of a settings page: a text box with a Browse button. The folder dialog is opened by the settings window of the plugin,
/// which writes the chosen path into "Value"
/// </summary>
internal sealed partial class PluginFolderItemViewModel : PluginValueItemViewModel
{
    public string Placeholder { get; }
    
    [ObservableProperty] private string _value = string.Empty;
    
    private readonly string _default;
    
    public PluginFolderItemViewModel(FolderSetting item, PluginSettingsService settings) : base(item, settings)
    {
        Placeholder = item.Placeholder ?? string.Empty;
        _default = item.Default;
        Reload();
    }
    
    partial void OnValueChanged(string value)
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
