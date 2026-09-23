using Avalonia.Controls;
using Avalonia.Interactivity;

namespace MusicWaffle.Desktop.Views.Dialog;

internal partial class ConfirmDialog : Window
{
    private ConfirmDialog()
    {
        InitializeComponent();
    }
    
    public ConfirmDialog(string title, string message) : this()
    {
        Title = title;
        MessageTextBlock.Text = message;
    }
    
    private void ConfirmBtnOnClick(object? sender, RoutedEventArgs e)
    {
        Close(true);
    }

    private void CancelBtnOnClick(object? sender, RoutedEventArgs e)
    {
        Close();
    }
}