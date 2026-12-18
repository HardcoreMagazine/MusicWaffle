using System;
using Avalonia.Controls;
using Avalonia.Interactivity;
using MusicWaffle.Localization;

namespace MusicWaffle.Desktop.Views.Dialog;

public partial class Notice : Window
{
    private Notice()
    {
        InitializeComponent();
    }
    
    public Notice(string titleKey, string messageKey) : this()
    {
        Title = LocalizationManager.Instance[titleKey];
        Message.Text = LocalizationManager.Instance[messageKey];
    }
    
    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);
        // without a focused control here, the table behind the dialog takes the keyboard
        OptionOk.Focus();
    }
    
    private void OptionOkBtnOnClick(object? sender, RoutedEventArgs e)
    {
        Close();
    }
}