using CommunityToolkit.Mvvm.ComponentModel;
using MusicWaffle.Desktop.Services.Plugins;
using MusicWaffle.Plugins.Models;

namespace MusicWaffle.Desktop.ViewModels.PluginSettings;

internal sealed partial class PluginTextItemViewModel : PluginValueItemViewModel
{
    public string Placeholder { get; }
    
    /// <summary>
    /// The character shown instead of the typed ones; '\0' = the text is shown as it is
    /// </summary>
    public char PasswordChar { get; }
    
    [ObservableProperty] private string _value = string.Empty;
    
    private readonly string _default;
    
    public PluginTextItemViewModel(TextSetting item, PluginSettingsService settings) : base(item, settings)
    {
        Placeholder = item.Placeholder ?? string.Empty;
        PasswordChar = item.IsSecret ? '*' : '\0';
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
