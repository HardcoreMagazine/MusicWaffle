using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using MusicWaffle.Desktop.Services;
using MusicWaffle.Desktop.Themes;

namespace MusicWaffle.Desktop.ViewModels;

public class SettingsViewModel
{
    public IReadOnlyList<Theme> ThemeList => ThemeService.AvailableThemes;

    private Theme _selectedTheme;
    public Theme SelectedTheme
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

    public ICommand ApplyCommand { get; }

    public SettingsViewModel()
    {
        _selectedTheme = ThemeService.Current;
        ApplyCommand = new RelayCommand(() => ThemeService.ApplyTheme(SelectedTheme));
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}