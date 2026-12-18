using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using MusicWaffle.Desktop.Models.Plugins;
using MusicWaffle.Desktop.Services.Plugins;
using MusicWaffle.Plugins.Models;

namespace MusicWaffle.Desktop.ViewModels.Dialog;

/// <summary>
/// A checkbox of a plugin on a tab of the track editor. Clicking it only changes "IsChecked": the plugin is told when the editor applies its changes
/// </summary>
internal partial class PluginEditorToggleViewModel : ViewModelBase
{
    public string Text { get; }
    
    /// <summary>
    /// False = the user can not change it
    /// </summary>
    public bool IsEnabled { get; }
    
    /// <summary>
    /// True when the state differs from the one the editor showed
    /// </summary>
    public bool IsChanged => IsChecked != _initial;
    
    [ObservableProperty] private bool _isChecked;
    
    private readonly PluginEditorToggleEntry _entry;
    private readonly EditorContext _context;
    private readonly bool _initial;
    
    public PluginEditorToggleViewModel(PluginEditorToggleEntry entry, EditorContext context, bool value)
    {
        _entry = entry;
        _context = context;
        _initial = value;
        
        Text = entry.Toggle.Text;
        IsEnabled = PluginEditorService.IsEnabled(entry, context);
        IsChecked = value;
    }
    
    /// <summary>
    /// Tells the plugin the state the user chose (taken when the user applied: the box can be clicked again while the track is written)
    /// </summary>
    public Task CommitAsync(bool value)
    {
        return PluginEditorService.ApplyAsync(_entry, _context, value);
    }
}
