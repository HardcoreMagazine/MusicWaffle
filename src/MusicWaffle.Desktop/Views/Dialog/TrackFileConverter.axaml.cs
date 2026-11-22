using Avalonia.Controls;
using Avalonia.Interactivity;
using MusicWaffle.Desktop.ViewModels.Dialog;

namespace MusicWaffle.Desktop.Views.Dialog;

public partial class TrackFileConverter : Window
{
    public TrackFileConverter()
    {
        InitializeComponent();
    }
    
    protected override void OnClosing(WindowClosingEventArgs e)
    {
        // the title-bar X is locked together with the buttons
        if (DataContext is TrackFileConverterViewModel { IsBusy: true })
        {
            e.Cancel = true;
        }
        base.OnClosing(e);
    }
    
    private async void ApplyBtnOnClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is TrackFileConverterViewModel vm && await vm.ConvertAsync())
        {
            Close();
        }
    }
    
    private void CancelBtnOnClick(object? sender, RoutedEventArgs e)
    {
        Close();
    }
}