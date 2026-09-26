using Avalonia.Controls;
using Avalonia.Input;
using MusicWaffle.Desktop.ViewModels;

namespace MusicWaffle.Desktop.Views;

internal partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }
    
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        
        if (DataContext is MainViewModel vm)
        {
            var settingsGui = vm.AppSettingsService.Current.GUI;
            
            //TODO: med: better hotkey processing & storing & multi-key bindings
            if (e.Key == settingsGui.PlayPauseHotkey)
            {
                vm.Player.Playing = !vm.Player.Playing;
                
                e.Handled = true;
            }
        }
    }
}