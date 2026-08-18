using System.Collections.Generic;
using System.Linq;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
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
        // dropdown opens on the currently active theme; falls back if service hasn't run yet
        _selectedTheme = ThemeService.Current ?? Registry.ThemeList.First(t => t.IsFallbackTheme);
        ApplyCommand = new RelayCommand(() => ThemeService.ApplyTheme(SelectedTheme));
    }
}