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
    public event PropertyChangedEventHandler? PropertyChanged;
    public ICommand ApplyCommand { get; }
    
    public IReadOnlyList<ThemeDefinition> ThemeList => ThemeEngine.AvailableThemes;
    private ThemeDefinition _selectedTheme;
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
    
    public IReadOnlyList<LanguageOption> LanguageList => LocalizationManager.Instance.AvailableLanguages;
    private LanguageOption _selectedLanguage;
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

    public SettingsViewModel()
    {
        _selectedTheme = ThemeEngine.Current;
        _selectedLanguage = LanguageList.FirstOrDefault(l => l.Code == LocalizationManager.Instance.CurrentCulture)
                            ?? LanguageList.First(x => x.Code == "en-001");
        
        ApplyCommand = new RelayCommand(() =>
        {
            ThemeEngine.ApplyTheme(SelectedTheme);

            LocalizationManager.Instance.LoadCulture(SelectedLanguage.Code);
        });
    }

    private new void OnPropertyChanged([CallerMemberName] string? name = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}