using Avalonia.Controls;
using Avalonia.Interactivity;

namespace MusicWaffle.Desktop.Views.Dialog;

public partial class RestartRequested : Window
{
    public RestartRequested()
    {
        InitializeComponent();
    }
    
    private void LaterOnClick(object? sender, RoutedEventArgs e)
    {
        Close();
    }

    private void RestartNowOnClick(object? sender, RoutedEventArgs e)
    {
        Close(true);
    }
}