using System;
using System.Collections.Generic;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using MusicWaffle.Core.Audio.Output;
using MusicWaffle.Core.Diagnostics;
using MusicWaffle.Desktop.Models.Messages;
using MusicWaffle.Desktop.Models.Settings;
using MusicWaffle.Desktop.Services.App;
using MusicWaffle.Desktop.Services.Playback;
using MusicWaffle.Desktop.Services.Plugins;
using MusicWaffle.Desktop.Services.ThemeService.Engine;
using MusicWaffle.Desktop.Services.ThemeService.Engine.Models;
using MusicWaffle.Localization;

namespace MusicWaffle.Desktop.ViewModels;

internal partial class SettingsViewModel : ViewModelBase
{
    public event Action? RestartRequested;
    public IReadOnlyList<LanguageOption> Languages => LocalizationManager.Instance.AvailableLanguages;
    public IReadOnlyList<ThemeDefinition> Themes => ThemeEngine.AvailableThemes;
    public IReadOnlyList<TableRowDensity> TableRowDensities { get; } = Enum.GetValues<TableRowDensity>();
    public IReadOnlyList<PlaybackDevice> AvailableDevices { get; } = AudioDeviceService.GetAvailableDevices(); // the list is read once: every read asks the sound system
    public IReadOnlyList<PluginItemViewModel> Plugins { get; }
    public bool HasPlugins => Plugins.Count > 0;
    
    [ObservableProperty] private AppSettings _snapshot;
    [ObservableProperty] private PlaybackDevice? _selectedDevice;
    [ObservableProperty] private ThemeDefinition? _selectedTheme;
    [ObservableProperty] private LanguageOption? _selectedLanguage;
    [ObservableProperty] private int _selectedScanPathIndex = -1;
    
    private readonly SettingsService _settingsService;
    
    public SettingsViewModel(SettingsService settingsService, PluginManager pluginManager)
    {
        _settingsService = settingsService;
        
        Plugins = pluginManager.Plugins.Select(x => new PluginItemViewModel(x, pluginManager)).ToList();
        Snapshot = settingsService.GetLiveSnapshot();
        SelectedTheme = ThemeEngine.Current;
        SelectedLanguage = LocalizationManager.Instance.CurrentLanguageOption;
        
        var device = AvailableDevices.FirstOrDefault(d => d.Id == Snapshot.Player.PlaybackDeviceId);
        if (device != null)
        {
            SelectedDevice = device;
        }
        else
        {
            // the saved playback device is not available any more: fall back to "no sound"
            Snapshot.Player.PlaybackDeviceId = AudioHost.NoSoundId;
            SelectedDevice = AvailableDevices.FirstOrDefault(x => x.Id == AudioHost.NoSoundId);
            
            Log.Write(LogType.INFO, "[SettingsViewModel] Unable to locate last used playback device, falling back to 'none'");
        }
    }

    partial void OnSelectedDeviceChanged(PlaybackDevice? value)
    {
        if (Snapshot != null && value != null)
        {
            Snapshot.Player.PlaybackDeviceId = value.Id;
        }
    }

    partial void OnSelectedLanguageChanged(LanguageOption? value)
    {
        if (Snapshot != null && value != null && Snapshot.General.LocaleCode != value.Code)
        {
            Snapshot.General.LocaleCode = value.Code;
        }
    }

    partial void OnSelectedThemeChanged(ThemeDefinition? value)
    {
        if (Snapshot != null && value != null && Snapshot.General.ThemeName != value.DisplayName)
        {
            Snapshot.General.ThemeName = value.DisplayName;
        }
    }
    
    [RelayCommand]
    private void ApplySnapshot()
    {
        // do not send PlaybackDeviceChanged yet: the backend reads the "Live" value, which has no change until the settings are applied
        var playDeviceChanged = _settingsService.Live.Player.PlaybackDeviceId != Snapshot.Player.PlaybackDeviceId;
        var densityChanged = _settingsService.Live.General.TableRowDensity != Snapshot.General.TableRowDensity;
        
        _settingsService.Apply(Snapshot, true, true, false);
        _settingsService.Save();
        
        // refresh current value (in case user keeps the window open)
        Snapshot = _settingsService.GetLiveSnapshot();
        
        if (playDeviceChanged)
        {
            WeakReferenceMessenger.Default.Send(new Messages.PlaybackDeviceChanged());
        }
        if (densityChanged)
        {
            WeakReferenceMessenger.Default.Send(new Messages.TableRowDensityChanged());
        }
        if (_settingsService.IsRestartRequired)
        {
            RestartRequested?.Invoke();
        }
    }
    
    [RelayCommand]
    private void ResetBasicToDefaults()
    {
        var defaults = new AppSettings();
        
        Snapshot.General = defaults.General;
        Snapshot.Player = defaults.Player;
        
        // do not send PlaybackDeviceChanged yet: the backend reads the "Live" value, which has no change until the settings are applied
        var playDeviceChanged = _settingsService.Live.Player.PlaybackDeviceId != Snapshot.Player.PlaybackDeviceId;
        var densityChanged = _settingsService.Live.General.TableRowDensity != Snapshot.General.TableRowDensity;
        
        _settingsService.Apply(defaults, true, true, false);
        _settingsService.Save();
        
        Snapshot = _settingsService.GetLiveSnapshot();
        SelectedTheme = Themes.FirstOrDefault(x => x.DisplayName == Snapshot.General.ThemeName);
        SelectedLanguage = Languages.FirstOrDefault(x => x.Code == Snapshot.General.LocaleCode);
        SelectedDevice = AvailableDevices.FirstOrDefault(x => x.Id == Snapshot.Player.PlaybackDeviceId);
        
        if (playDeviceChanged)
        {
            WeakReferenceMessenger.Default.Send(new Messages.PlaybackDeviceChanged());
        }
        if (densityChanged)
        {
            WeakReferenceMessenger.Default.Send(new Messages.TableRowDensityChanged());
        }
        RestartRequested?.Invoke();
    }
    
    [RelayCommand]
    private void ResetGUIToDefaults()
    {
        var defaults = new AppSettings();
        
        Snapshot.GUI = defaults.GUI;
        
        _settingsService.Apply(defaults, false, false, true);
        _settingsService.Save();
        
        RestartRequested?.Invoke();
    }
}