using Avalonia.Controls;
using Avalonia.Interactivity;

namespace MusicWaffle.Desktop.Views.Popup;

public partial class RestartDialog : Window
{
    public RestartDialog()
    {
        InitializeComponent();
    }
    
    private void LaterOnClick(object? sender, RoutedEventArgs e)
    {
        Close(false);
    }

    private void RestartNowOnClick(object? sender, RoutedEventArgs e)
    {
        Close(true);
    }
}