using System;
using Avalonia.Controls;
using Avalonia.Interactivity;
using MusicWaffle.Desktop.ViewModels.Dialog;

namespace MusicWaffle.Desktop.Views.Dialog;

public partial class AddRadioStation : Window
{
    public AddRadioStation()
    {
        InitializeComponent();
    }

    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);
        UrlBox.Focus();
    }

    private void ApplyBtnOnClick(object? sender, RoutedEventArgs e)
    {
        // on failure the window stays open and shows the message
        if (DataContext is AddRadioStationViewModel vm && vm.TryAdd())
        {
            Close();
        }
    }
    
    private void CancelBtnOnClick(object? sender, RoutedEventArgs e)
    {
        Close();
    }
}