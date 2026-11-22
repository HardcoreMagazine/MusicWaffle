using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using MusicWaffle.Desktop.ViewModels.Dialog;

namespace MusicWaffle.Desktop.Views.Dialog;

public partial class ColumnCustomization : Window
{
    public ColumnCustomization()
    {
        InitializeComponent();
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