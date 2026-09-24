using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using MusicWaffle.Desktop.ViewModels.Popup;

namespace MusicWaffle.Desktop.Views.Dialog;

internal partial class ColumnCustomizationWindow : Window
{
    public ColumnCustomizationWindow(ColumnCustomizationViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
    
    private void AvailableListOnDoubleClick(object? sender, TappedEventArgs e)
    {
        if (DataContext is ColumnCustomizationViewModel vm && vm.MoveToActiveCommand.CanExecute(null))
        {
            vm.MoveToActiveCommand.Execute(null);
        }
    }

    private void ActiveListOnDoubleClick(object? sender, TappedEventArgs e)
    {
        if (DataContext is ColumnCustomizationViewModel vm && vm.MoveToAvailableCommand.CanExecute(null))
        {
            vm.MoveToAvailableCommand.Execute(null);
        }
    }
    
    private void OnApplyClick(object? sender, RoutedEventArgs e)
    {
        Close(true);
    }

    private void OnCancelClick(object? sender, RoutedEventArgs e)
    {
        Close();
    }
}