using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MusicWaffle.Desktop.Models.Plugins;
using MusicWaffle.Desktop.Services.Plugins;
using MusicWaffle.Plugins.Models;

namespace MusicWaffle.Desktop.ViewModels.Dialog;

/// <summary>
/// A button of a plugin on a tab of the track editor: disabled while its action runs
/// </summary>
internal partial class PluginEditorActionViewModel : ViewModelBase
{
    public string Text { get; }
    
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RunCommand))]
    private bool _isBusy;
    
    private readonly PluginEditorEntry _entry;
    private readonly EditorContext _context;
    private readonly bool _isEnabled;
    
    public PluginEditorActionViewModel(PluginEditorEntry entry, EditorContext context)
    {
        _entry = entry;
        _context = context;
        
        Text = entry.Action.Text;
        _isEnabled = PluginEditorService.IsEnabled(entry, context);
    }
    
    [RelayCommand(CanExecute = nameof(CanRun))]
    private async Task Run()
    {
        IsBusy = true;
        try
        {
            await PluginEditorService.RunAsync(_entry, _context);
        }
        finally
        {
            IsBusy = false;
        }
    }
    
    private bool CanRun() => _isEnabled && !IsBusy;
}
