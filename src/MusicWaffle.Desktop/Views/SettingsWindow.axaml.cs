using Avalonia.Controls;
using MusicWaffle.Desktop.ViewModels;

namespace MusicWaffle.Desktop.Views;

public partial class SettingsWindow : Window
{
    public SettingsWindow()
    {
        InitializeComponent();
        DataContext = new SettingsViewModel(); // set manually because 'auto-binding' doesn't work here
    }
}