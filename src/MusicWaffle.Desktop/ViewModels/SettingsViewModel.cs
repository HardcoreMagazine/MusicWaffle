using System;
using System.Collections.Generic;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MusicWaffle.Core.Diagnostics;
using MusicWaffle.Desktop.Models.Settings;
using MusicWaffle.Desktop.Services;
using MusicWaffle.Desktop.Services.ThemeService.Engine;
using MusicWaffle.Desktop.Services.ThemeService.Engine.Models;
using MusicWaffle.Localization;
using AppSettings = MusicWaffle.Desktop.Models.Settings.AppSettings;

namespace MusicWaffle.Desktop.ViewModels;

internal partial class SettingsViewModel : ViewModelBase
{
    public event Action? RestartRequested;
    
    public IReadOnlyList<ThemeDefinition> Themes => ThemeEngine.AvailableThemes;
    public IReadOnlyList<LanguageOption> Languages => LocalizationManager.Instance.AvailableLanguages;
    public IReadOnlyList<PlaybackDevice> AvailableDevices { get; }

    [ObservableProperty]
    private ThemeDefinition? _theme = ThemeEngine.Current;
    
    [ObservableProperty]
    private LanguageOption? _language = LocalizationManager.Instance.AvailableLanguages
        .FirstOrDefault(x => x.Code == LocalizationManager.Instance.CurrentCulture);
    
    [ObservableProperty]
    private AppSettings _snapshot;
    
    [ObservableProperty]
    private PlaybackDevice? _selectedDevice;
    
    [ObservableProperty]
    private int _selectedScanPathIndex = -1;
    
    private readonly AppSettingsService _appSettingsService;
    
    public SettingsViewModel(AppSettingsService appSettingsService)
    {
        _appSettingsService = appSettingsService;
        
        AvailableDevices = AudioDeviceService.GetAvailableDevices();
        
        Snapshot = _appSettingsService.GetSnapshot();
        
        var device = AvailableDevices.FirstOrDefault(d => d.Index == Snapshot.General.PlaybackDeviceIndex);
        if (device != null)
        {
            SelectedDevice = device;
        }
        else
        {
            // something has gone wrong: device was lost/disconnected/etc
            // reset index to "none"
            Snapshot.General.PlaybackDeviceIndex = 0;
            // set selection to "none"
            SelectedDevice = AvailableDevices.First(x => x.Index == 0);
            // log incident
            Log.Write(LogType.WARNING, "Unable to locate last used playback device, falling back to 'none'");
        }
    }
    
    partial void OnLanguageChanged(LanguageOption? value)
    {
        if (Snapshot != null && value != null && Snapshot.General.LocaleCode != value.Code)
        {
            Snapshot.General.LocaleCode = value.Code;
        }
    }
    
    partial void OnThemeChanged(ThemeDefinition? value)
    {
        if (Snapshot != null && value != null && Snapshot.General.ThemeName != value.DisplayName)
        {
            Snapshot.General.ThemeName = value.DisplayName;
        }
    }
    
    partial void OnSelectedDeviceChanged(PlaybackDevice? value)
    {
        if (Snapshot != null && value != null)
        {
            Snapshot.General.PlaybackDeviceIndex = value.Index;
        }
    }
    
    [RelayCommand]
    private void ApplySnapshot()
    {
        _appSettingsService.Apply(Snapshot);
        
        if (_appSettingsService.IsRestartRequired)
        {
            // we use dumb-firing mechanism in this case because either change will require restart
            if (Theme != null)
            {
                ThemeEngine.ApplyTheme(Theme);
            }
            
            if (Language != null)
            {
                LocalizationManager.Instance.LoadCulture(Language.Code);
            }
            
            RestartRequested?.Invoke();
        }
    }
    
    [RelayCommand]
    private void ResetToDefaults()
    {
        var defaults = new AppSettings();
        
        Snapshot.General = defaults.General;
        Snapshot.Player = defaults.Player;
        
        ApplySnapshot();
    }
    
    [RelayCommand]
    private void ResetInterfaceToDefaults()
    {
        var defaults = new AppSettings();
        _appSettingsService.ApplyInterface(defaults);
    }
}