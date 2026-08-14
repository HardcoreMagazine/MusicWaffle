using Avalonia.Interactivity;

namespace MusicWaffle.Desktop.Views;

public partial class MainWindow : WindowBase
{
    public MainWindow()
    {
        InitializeComponent();
    }
    
    private void MinimizeWindow(object? sender, RoutedEventArgs e) => base.MinimizeWindow(this);

    private void MaximizeWindow(object? sender, RoutedEventArgs e) => base.MaximizeWindow(this);
    
    private void CloseWindow(object? sender, RoutedEventArgs e) => base.CloseWindow(this);
    
    private void AboutMenuOnClick(object? sender, RoutedEventArgs e) => new AboutWindow().Show(this);
}