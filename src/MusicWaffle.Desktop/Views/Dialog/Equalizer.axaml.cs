using System;
using Avalonia.Controls;
using Avalonia.Interactivity;
using MusicWaffle.Desktop.ViewModels.Dialog;

namespace MusicWaffle.Desktop.Views.Dialog;

public partial class Equalizer : Window
{
    public Equalizer()
    {
        InitializeComponent();
    }
    
    protected override void OnClosed(EventArgs e)
    {
        base.OnClosed(e);
        
        if (DataContext is EqualizerViewModel vm)
        {
            vm.Save();
        }
    }
    
    private void ApplyBtnOnClick(object? sender, RoutedEventArgs e)
    {
        Close();
    }
}