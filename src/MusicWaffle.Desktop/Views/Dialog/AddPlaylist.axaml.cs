using System;
using Avalonia.Controls;
using Avalonia.Interactivity;
using MusicWaffle.Desktop.ViewModels.Dialog;

namespace MusicWaffle.Desktop.Views.Dialog;

public partial class AddPlaylist : Window
{
    public AddPlaylist()
    {
        InitializeComponent();
    }
    
    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);
        NameBox.Focus();
    }
    
    private void ApplyBtnOnClick(object? sender, RoutedEventArgs e)
    {
        // on failure the window stays open and shows the message
        if (DataContext is AddPlaylistViewModel vm && vm.TrySave())
        {
            Close();
        }
    }
    
    private void CancelBtnOnClick(object? sender, RoutedEventArgs e)
    {
        Close();
    }
}