using Avalonia.Controls;
using Avalonia.Interactivity;
using MusicWaffle.Desktop.ViewModels.Dialog;

namespace MusicWaffle.Desktop.Views.Dialog;

public partial class RadioStationPropertyEditor : Window
{
    public RadioStationPropertyEditor()
    {
        InitializeComponent();
    }
    
    private void ApplyBtnOnClick(object? sender, RoutedEventArgs e)
    {
        // on failure the window stays open and shows the message
        if (DataContext is RadioStationPropertyEditorViewModel vm && vm.TryUpdate())
        {
            Close();
        }
    }
    
    private void CancelBtnOnClick(object? sender, RoutedEventArgs e)
    {
        Close();
    }
}