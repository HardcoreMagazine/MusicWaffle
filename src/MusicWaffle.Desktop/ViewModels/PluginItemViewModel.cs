using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Messaging;
using MusicWaffle.Core.Diagnostics;
using MusicWaffle.Desktop.Models.Messages;
using MusicWaffle.Desktop.Models.Plugins;
using MusicWaffle.Desktop.Services.Plugins;
using MusicWaffle.Desktop.ViewModels.PluginSettings;
using MusicWaffle.Localization;
using MusicWaffle.Plugins;

namespace MusicWaffle.Desktop.ViewModels;

/// <summary>
/// One row of the "Plugins" tab: the checkbox starts or stops the plugin at once ("Apply" is not involved).
/// A running plugin that declared a settings page gets a Settings button in its row: the page opens in a window of its own
/// </summary>
internal partial class PluginItemViewModel : ViewModelBase, IRecipient<Messages.PluginStatusChanged>
{
    public string Name => _plugin.Manifest.Name;
    public string Details
    {
        get
        {
            var parts = new List<string>(2);
            if (!string.IsNullOrWhiteSpace(_plugin.Manifest.Version))
            {
                parts.Add(_plugin.Manifest.Version);
            }
            if (!string.IsNullOrWhiteSpace(_plugin.Manifest.Author))
            {
                parts.Add($"{LocalizationManager.Instance["Data_Author"]}: {_plugin.Manifest.Author}");
            }
            return string.Join(" - ", parts);
        }
    }
    public bool HasNameAndDetails => !string.IsNullOrWhiteSpace(Name) && !string.IsNullOrWhiteSpace(Details);
    public string Description => _plugin.Manifest.Description;
    public bool HasDescription => !string.IsNullOrWhiteSpace(_plugin.Manifest.Description);
    public string PermissionsText { get; }
    public bool CanToggle => !IsBusy && _plugin.Status != PluginStatus.Incompatible;
    
    /// <summary>
    /// The lines of the settings page of the plugin; empty while the plugin is not running or has no page
    /// </summary>
    public ObservableCollection<PluginSettingItemViewModel> SettingsItems { get; } = [];
    public bool HasSettings => SettingsItems.Count > 0;
    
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
    private PluginSettingsService? _settings;
    private WeakListener<PluginItemViewModel>? _pageListener;
    
    public PluginItemViewModel(PluginHandle plugin, PluginManager manager)
    {
        _plugin = plugin;
        _manager = manager;
        PermissionsText = GetPermissionsText();
        
        Refresh();
        WeakReferenceMessenger.Default.RegisterAll(this);
    }
    
    partial void OnIsEnabledChanged(bool value)
    {
        if (!_refreshing)
        {
            _ = ApplyAsync(value);
        }
    }
    
    public void Receive(Messages.PluginStatusChanged message)
    {
        if (message.Plugin == _plugin)
        {
            // comes from a background thread
            Dispatcher.UIThread.Post(Refresh);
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
        AttachSettings();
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
    
    private string GetPermissionsText()
    {
        var names = _plugin.Manifest.Permissions
            // a permission this version does not know (a plugin of a newer application) is shown as it is written
            .Select(x => PluginPermission.All.Contains(x) ? LocalizationManager.Instance[$"PluginPermission_{x.Replace('.', '_')}"] : x)
            .ToList();
        
        return $"{LocalizationManager.Instance["Plugins_Permissions"]}: {(names.Count > 0 
            ? string.Join(", ", names) 
            : LocalizationManager.Instance["Plugins_NoPermissions"])}";
    }
    
    /// <summary>
    /// Follows the settings of the running plugin (a restart gives it new ones); nothing is followed while it is not running
    /// </summary>
    private void AttachSettings()
    {
        var settings = _plugin.Status == PluginStatus.Running ? _plugin.Context?.HostSettings : null;
        if (!ReferenceEquals(settings, _settings))
        {
            if (_settings != null && _pageListener != null)
            {
                _settings.PageChanged -= _pageListener.Handle;
            }
            
            _settings = settings;
            _pageListener = null;
            if (settings != null)
            {
                // the settings of a plugin outlive the window: the row is held weakly
                _pageListener = new WeakListener<PluginItemViewModel>(this, static row => row.RebuildSettings());
                settings.PageChanged += _pageListener.Handle;
            }
            
            RebuildSettings();
        }
    }
    
    private void RebuildSettings()
    {
        foreach (var old in SettingsItems)
        {
            old.Dispose();
        }
        SettingsItems.Clear();
        
        if (_settings is { Page: { } page })
        {
            foreach (var item in page.Items)
            {
                if (PluginSettingItemViewModel.Create(item, _settings) is { } created)
                {
                    SettingsItems.Add(created);
                }
            }
        }
        
        OnPropertyChanged(nameof(HasSettings));
    }
}
