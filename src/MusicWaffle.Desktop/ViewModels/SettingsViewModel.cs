using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using MusicWaffle.Desktop.Services.ThemeService.Engine;
using MusicWaffle.Desktop.Services.ThemeService.Engine.Models;
using MusicWaffle.Localization;

namespace MusicWaffle.Desktop.ViewModels;

internal class SettingsViewModel : ViewModelBase
{
    public event Action? RestartRequested;
    public new event PropertyChangedEventHandler? PropertyChanged;
    public ICommand ApplyCommand { get; }
    
    public IReadOnlyList<ThemeDefinition> ThemeList => ThemeEngine.AvailableThemes;
    public IReadOnlyList<LanguageOption> LanguageList => LocalizationManager.Instance.AvailableLanguages;
    
    public ThemeDefinition SelectedTheme
    {
        get => _selectedTheme;
        set
        {
            if (_selectedTheme != value)
            {
                _selectedTheme = value;
                OnPropertyChanged();
            }
        }
    }
    public LanguageOption SelectedLanguage
    {
        get => _selectedLanguage;
        set
        {
            if (_selectedLanguage != value) // no apply if current
            {
                _selectedLanguage = value; 
                OnPropertyChanged();
            }
        }
    }
    
    private ThemeDefinition _selectedTheme;
    private LanguageOption _selectedLanguage;

    public SettingsViewModel()
    {
        _selectedTheme = ThemeEngine.Current;
        _selectedLanguage = LocalizationManager.Instance.AvailableLanguages
            .First(x => x.Code == LocalizationManager.Instance.CurrentCulture);
        
        ApplyCommand = new RelayCommand(() =>
        {
            // if (SelectedLanguage.Code != LocalizationManager.Instance.CurrentCulture
            //     || SelectedTheme.DisplayName != ThemeEngine.Current.DisplayName)
            // {
                ThemeEngine.ApplyTheme(SelectedTheme);
            
                LocalizationManager.Instance.LoadCulture(SelectedLanguage.Code);
                RestartRequested?.Invoke();
            // }
        });
    }

    private new void OnPropertyChanged([CallerMemberName] string? name = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}