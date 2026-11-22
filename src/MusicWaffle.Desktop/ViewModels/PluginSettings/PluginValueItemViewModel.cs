using MusicWaffle.Desktop.Services.Plugins;
using MusicWaffle.Plugins.Models;

namespace MusicWaffle.Desktop.ViewModels.PluginSettings;

/// <summary>
/// A line of a settings page that holds a value of the plugin. The value is read when the line is created and every time
/// the plugin (or anyone else) changes it; a change made here is written at once
/// </summary>
internal abstract class PluginValueItemViewModel : PluginSettingItemViewModel
{
    protected PluginSettingsService Settings { get; }
    protected string Key { get; }
    
    /// <summary>
    /// True while the value is set from the settings: it is not a change made by the user
    /// </summary>
    protected bool IsReloading { get; private set; }
    
    private readonly WeakListener<PluginValueItemViewModel> _listener;
    
    protected PluginValueItemViewModel(ValueSetting item, PluginSettingsService settings) : base(item)
    {
        Settings = settings;
        Key = item.Key;
        
        // the settings of a plugin outlive the window: the line is held weakly. Only the changes of its own key matter
        _listener = new WeakListener<PluginValueItemViewModel>(this, static line => line.Reload(), Key);
        settings.ValueChanged += _listener.Handle;
    }
    
    public override void Dispose()
    {
        Settings.ValueChanged -= _listener.Handle;
    }
    
    /// <summary>
    /// Takes the value from the settings. Call it at the end of the constructor of the type that holds the value
    /// </summary>
    protected void Reload()
    {
        IsReloading = true;
        try
        {
            ReadValue();
        }
        finally
        {
            IsReloading = false;
        }
    }
    
    protected abstract void ReadValue();
}
