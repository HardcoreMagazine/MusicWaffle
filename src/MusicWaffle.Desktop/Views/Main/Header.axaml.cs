using Avalonia.Controls;
using Avalonia.Interactivity;

namespace MusicWaffle.Desktop.Views.Main;

public partial class Header : UserControl
{
    private Window? ParentWindow => TopLevel.GetTopLevel(this) as Window;
    
    public Header()
    {
        InitializeComponent();
    }
    
    private void AboutMenuOnClick(object? sender, RoutedEventArgs e)
    {
        new AboutWindow().Show(ParentWindow);
    }
    
    private void SettingsBtnOnClick(object? sender, RoutedEventArgs e)
    {
        new SettingsWindow().Show(ParentWindow);
    }

    private void ExitBtnOnClick(object? sender, RoutedEventArgs e)
    {
        ParentWindow.Close();
    }
}