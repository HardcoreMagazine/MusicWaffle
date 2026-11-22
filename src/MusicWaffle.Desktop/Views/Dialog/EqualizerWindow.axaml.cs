using System;
using Avalonia.Controls;
using MusicWaffle.Desktop.ViewModels.Dialog;

namespace MusicWaffle.Desktop.Views.Dialog;

public partial class EqualizerWindow : Window
{
    public EqualizerWindow()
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
}