using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using MusicWaffle.Desktop.Services.ThemeService.Engine;
using MusicWaffle.Desktop.Services.ThemeService.Engine.Models;

namespace MusicWaffle.Desktop.ViewModels;

internal class SettingsViewModel : INotifyPropertyChanged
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

    public SettingsViewModel()
    {
        _selectedTheme = ThemeEngine.Current;
        ApplyCommand = new RelayCommand(() => ThemeEngine.ApplyTheme(SelectedTheme));
    }

    private void OnPropertyChanged([CallerMemberName] string? name = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}