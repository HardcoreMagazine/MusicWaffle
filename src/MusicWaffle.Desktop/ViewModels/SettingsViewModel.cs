using System;
using System.Collections.Generic;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using MusicWaffle.Core.Diagnostics;
using MusicWaffle.Desktop.Models.Messages;
using MusicWaffle.Desktop.Models.Settings;
using MusicWaffle.Desktop.Services;
using MusicWaffle.Desktop.Services.ThemeService.Engine;
using MusicWaffle.Desktop.Services.ThemeService.Engine.Models;
using MusicWaffle.Localization;

namespace MusicWaffle.Desktop.ViewModels;

internal partial class SettingsViewModel : ViewModelBase
{
    public event Action? RestartRequested;
    public IReadOnlyList<LanguageOption> Languages => LocalizationManager.Instance.AvailableLanguages;
    public IReadOnlyList<ThemeDefinition> Themes => ThemeEngine.AvailableThemes;
    public IReadOnlyList<PlaybackDevice> AvailableDevices => AudioDeviceService.GetAvailableDevices();
    
    private readonly SettingsService _settingsService;
    [ObservableProperty] private AppSettings _snapshot;
    [ObservableProperty] private PlaybackDevice? _selectedDevice;
    [ObservableProperty] private ThemeDefinition? _selectedTheme;
    [ObservableProperty] private LanguageOption? _selectedLanguage;
    [ObservableProperty] private int _selectedScanPathIndex = -1;
    
    public SettingsViewModel(SettingsService settingsService)
    {
        _settingsService = settingsService;
        
        Snapshot = settingsService.GetLiveSnapshot();
        SelectedTheme = ThemeEngine.Current;
        SelectedLanguage = LocalizationManager.Instance.CurrentLanguageOption;
        
        var device = AvailableDevices.FirstOrDefault(d => d.Index == Snapshot.Player.PlaybackDeviceIndex);
        if (device != null)
        {
            SelectedDevice = device;
        }
        else
        {
            // something has gone wrong, device was lost -> reset to "none"
            Snapshot.Player.PlaybackDeviceIndex = 0;
            SelectedDevice = AvailableDevices.FirstOrDefault(x => x.Index == 0);
            
            Log.Write(LogType.INFO, "[SettingsViewModel] Unable to locate last used playback device, falling back to 'none'");
        }
    }

    partial void OnSelectedDeviceChanged(PlaybackDevice? value)
    {
        if (Snapshot != null && value != null)
        {
            Snapshot.Player.PlaybackDeviceIndex = value.Index;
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
        // we can't send 'Messages.PlaybackDeviceChanged' right away as the backend logic relies on "Live" value
        var playDeviceChanged = _settingsService.Live.Player.PlaybackDeviceIndex != Snapshot.Player.PlaybackDeviceIndex;
        
        _settingsService.Apply(Snapshot, true, true, false);
        _settingsService.Save();
        
        if (playDeviceChanged)
        {
            WeakReferenceMessenger.Default.Send(new Messages.PlaybackDeviceChanged());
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
        
        // we can't send 'Messages.PlaybackDeviceChanged' right away as the backend logic relies on "Live" value
        var playDeviceChanged = _settingsService.Live.Player.PlaybackDeviceIndex != Snapshot.Player.PlaybackDeviceIndex;
        
        _settingsService.Apply(defaults, true, true, false);
        _settingsService.Save();
        
        if (playDeviceChanged)
        {
            WeakReferenceMessenger.Default.Send(new Messages.PlaybackDeviceChanged());
        }
        if (_settingsService.IsRestartRequired)
        {
            RestartRequested?.Invoke();
        }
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