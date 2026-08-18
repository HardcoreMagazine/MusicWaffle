using System.Collections.Generic;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using MusicWaffle.Desktop.Services;
using MusicWaffle.Desktop.Themes;

namespace MusicWaffle.Desktop.ViewModels;

public class SettingsViewModel
{
    public IReadOnlyList<Theme> ThemeList => Registry.ThemeList;

    private Theme _selectedTheme;
    public Theme SelectedTheme
    {
        get => _selectedTheme;
        set
        {
            if (_selectedTheme != value)
            {
                _selectedTheme = value;
            }
        }
    }

    public ICommand ApplyCommand { get; }

    public SettingsViewModel()
    {
        // dropdown opens on the currently active theme
        _selectedTheme = ThemeService.Current;
        ApplyCommand = new RelayCommand(() => ThemeService.ApplyTheme(SelectedTheme));
    }
}