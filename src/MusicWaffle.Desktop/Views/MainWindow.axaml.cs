using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using MusicWaffle.Desktop.ViewModels;

namespace MusicWaffle.Desktop.Views;

internal partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    private void AboutMenuOnClick(object? sender, RoutedEventArgs e)
    {
        new AboutWindow().Show(this);
    }
    
    private void SettingsBtnOnClick(object? sender, RoutedEventArgs e)
    {
        new SettingsWindow().Show(this);
    }

    private void ExitBtnOnClick(object? sender, RoutedEventArgs e)
    {
        Close();
    }

    private void MainTableOnDoubleClick(object? sender, TappedEventArgs e)
    {
        // on table row double click:
        var row = (e.Source as Visual)?.FindAncestorOfType<TreeDataGridRow>(includeSelf: true);
        if (row?.DataContext is Models.Track item && DataContext is MainViewModel vm)
        {
            // call method inside ViewModel:
            vm.MainTableRowOnDoubleClick(item);
        }
    }
    
    private void QueueItemOnDoubleClick(object? sender, TappedEventArgs e)
    {
        var container = (e.Source as Visual)?.FindAncestorOfType<Grid>(includeSelf: true);
        if (container?.DataContext is Models.Track track && DataContext is MainViewModel vm)
        {
            vm.QueueItemOnDoubleClick(track);
        }
    }
}