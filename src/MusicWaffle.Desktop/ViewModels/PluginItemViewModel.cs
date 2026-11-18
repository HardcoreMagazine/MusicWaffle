using System;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Messaging;
using MusicWaffle.Core.Diagnostics;
using MusicWaffle.Desktop.Models.Messages;
using MusicWaffle.Desktop.Services.Plugins;
using MusicWaffle.Localization;

namespace MusicWaffle.Desktop.ViewModels;

/// <summary>
/// One row of the "Plugins" tab: the checkbox starts or stops the plugin at once ("Apply" is not involved)
/// </summary>
internal partial class PluginItemViewModel : ViewModelBase, IRecipient<Messages.PluginStatusChanged>
{
    public string Name => _plugin.Manifest.Name;
    public string Details => string.Join(" · ", new[] { _plugin.Manifest.Version, _plugin.Manifest.Author }
        .Where(x => !string.IsNullOrWhiteSpace(x)));
    public string Description => _plugin.Manifest.Description;
    public bool CanToggle => !IsBusy && _plugin.Status != PluginStatus.Incompatible;
    
    [ObservableProperty]
    private bool _isEnabled;
    
    [ObservableProperty]
    private string _statusText = string.Empty;
    
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanToggle))]
    private bool _isBusy;
    
    private readonly PluginHandle _plugin;
    private readonly PluginManager _manager;
    private bool _refreshing; // the values are set by code: it is not a click of the user
    
    public PluginItemViewModel(PluginHandle plugin, PluginManager manager)
    {
        _plugin = plugin;
        _manager = manager;
        
        Refresh();
        WeakReferenceMessenger.Default.RegisterAll(this);
    }
    
    public void Receive(Messages.PluginStatusChanged message)
    {
        if (message.Plugin == _plugin)
        {
            // comes from a background thread
            Dispatcher.UIThread.Post(Refresh);
        }
    }
    
    partial void OnIsEnabledChanged(bool value)
    {
        if (!_refreshing)
        {
            _ = ApplyAsync(value);
        }
    }
    
    private async Task ApplyAsync(bool enabled)
    {
        IsBusy = true;
        if (enabled)
        {
            StatusText = LocalizationManager.Instance["PluginStatus_Starting"];
        }
        
        try
        {
            await _manager.SetEnabledAsync(_plugin.Manifest.ID, enabled);
        }
        catch (Exception ex)
        {
            Log.Write(LogType.ERROR, $"[PluginItemViewModel] Failed to switch '{_plugin.Manifest.ID}': '{ex.Message}'");
        }
        finally
        {
            IsBusy = false;
            Refresh();
        }
    }
    
    private void Refresh()
    {
        _refreshing = true;
        IsEnabled = _plugin.IsEnabled;
        _refreshing = false;
        
        StatusText = GetStatusText();
        OnPropertyChanged(nameof(CanToggle));
    }
    
    private string GetStatusText()
    {
        return _plugin.Status switch
        {
            PluginStatus.Running => LocalizationManager.Instance["PluginStatus_Running"],
            PluginStatus.Faulted => $"{LocalizationManager.Instance["PluginStatus_Faulted"]}: {_plugin.StatusReason}",
            PluginStatus.Incompatible => $"{LocalizationManager.Instance["PluginStatus_Incompatible"]}: {_plugin.StatusReason}",
            _ => LocalizationManager.Instance[_plugin.IsEnabled ? "PluginStatus_Starting" : "PluginStatus_Disabled"]
        };
    }
}
