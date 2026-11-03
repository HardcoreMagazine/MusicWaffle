using Avalonia.Controls;
using Avalonia.Interactivity;
using MusicWaffle.Localization;

namespace MusicWaffle.Desktop.Views.Dialog;

public partial class Confirm : Window
{
    private Confirm()
    {
        InitializeComponent();
    }
    
    public Confirm(string titleKey, string messageKey, string optionYesKey = "Action_Confirm", string optionNoKey = "Action_Cancel") : this()
    {
        Title = LocalizationManager.Instance[titleKey];
        Message.Text = LocalizationManager.Instance[messageKey];
        OptionYes.Content = LocalizationManager.Instance[optionYesKey];
        OptionNo.Content = LocalizationManager.Instance[optionNoKey];
    }
    
    private void OptionYesBtnOnClick(object? sender, RoutedEventArgs e)
    {
        Close(true);
    }
    
    private void OptionNoBtnOnClick(object? sender, RoutedEventArgs e)
    {
        Close();
    }
}