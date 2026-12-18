using System;
using MusicWaffle.Desktop.Services.Plugins;
using MusicWaffle.Plugins.Models;

namespace MusicWaffle.Desktop.ViewModels.PluginSettings;

/// <summary>
/// One line of the settings page a plugin declared (see "SettingsPage"), as the settings window of the plugin shows it
/// </summary>
internal abstract class PluginSettingItemViewModel : ViewModelBase, IDisposable
{
    public string Label { get; }
    public string Description { get; }
    public bool HasDescription => !string.IsNullOrWhiteSpace(Description);
    
    protected PluginSettingItemViewModel(SettingItem item)
    {
        Label = item.Label;
        Description = item.Description ?? string.Empty;
    }
    
    /// <summary>
    /// The view model of the item, null for an item type this version of the application does not know
    /// </summary>
    public static PluginSettingItemViewModel? Create(SettingItem item, PluginSettingsService settings)
    {
        return item switch
        {
            HeadingSetting => new PluginHeadingItemViewModel(item),
            ToggleSetting toggle => new PluginToggleItemViewModel(toggle, settings),
            TextSetting text => new PluginTextItemViewModel(text, settings),
            FolderSetting folder => new PluginFolderItemViewModel(folder, settings),
            NumberSetting number => new PluginNumberItemViewModel(number, settings),
            ChoiceSetting choice => new PluginChoiceItemViewModel(choice, settings),
            ButtonSetting button => new PluginButtonItemViewModel(button, settings),
            _ => null
        };
    }
    
    /// <summary>
    /// Stops listening to the settings
    /// </summary>
    public virtual void Dispose()
    {
    }
}
