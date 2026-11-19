using MusicWaffle.Plugins.Models;

namespace MusicWaffle.Desktop.ViewModels.PluginSettings;

/// <summary>
/// A title between the lines of a settings page
/// </summary>
internal sealed class PluginHeadingItemViewModel : PluginSettingItemViewModel
{
    public PluginHeadingItemViewModel(SettingItem item) : base(item)
    {
    }
}
