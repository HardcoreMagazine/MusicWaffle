using Avalonia.Controls;
using Avalonia.Interactivity;

namespace MusicWaffle.Desktop.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    private void AboutMenuOnClick(object? sender, RoutedEventArgs e)
    {
        new AboutWindow().Show(this);
    }

    private void ExitMenuOnClick(object? sender, RoutedEventArgs e)
    {
        Close();
    }
}