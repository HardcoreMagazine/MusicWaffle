using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MusicWaffle.Desktop.Models;
using MusicWaffle.Desktop.Services;
using MusicWaffle.Desktop.Services.ThemeService.Engine;
using MusicWaffle.Desktop.Services.ThemeService.Engine.Models;
using MusicWaffle.Localization;

namespace MusicWaffle.Desktop.ViewModels;

internal partial class SettingsViewModel : ViewModelBase
{
    public event Action? RestartRequested;
    
    public IReadOnlyList<ThemeDefinition> Themes => ThemeEngine.AvailableThemes;
    public IReadOnlyList<LanguageOption> Languages => LocalizationManager.Instance.AvailableLanguages;

    [ObservableProperty]
    private ThemeDefinition? _theme = ThemeEngine.Current;
    
    [ObservableProperty]
    private LanguageOption? _language = LocalizationManager.Instance.AvailableLanguages
        .FirstOrDefault(x => x.Code == LocalizationManager.Instance.CurrentCulture);
    
    [ObservableProperty]
    private AppSettings _snapshot;
    
    private readonly AppSettingsService _appSettingsService;
    
    public SettingsViewModel(AppSettingsService appSettingsService)
    {
        _appSettingsService = appSettingsService;

        // instead of using live values -> capture a snapshot of current
        // and use it inside settings window
        // so when the user doesn't hit 'apply' - no changes are made
        Snapshot = _appSettingsService.GetSnapshot();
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
        //TODO: high: popup window with confirmation @ need to make dynamic popup window...
        var defaults = new AppSettings();
        
        Snapshot.General = defaults.General;
        Snapshot.Player = defaults.Player;
        
        ApplySnapshot();
    }
    
    [RelayCommand]
    private void ResetInterfaceToDefaults()
    {
        //TODO: high: popup window with confirmation @ need to make dynamic popup window...
        var defaults = new AppSettings();
        _appSettingsService.ApplyInterface(defaults);
    }
}