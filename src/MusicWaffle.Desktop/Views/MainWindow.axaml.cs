using Avalonia.Controls;
using Avalonia.Interactivity;
using MusicWaffle.Desktop.ViewModels;
using MusicWaffle.Desktop.ViewModels.Dialog;
using MusicWaffle.Desktop.Views.Dialog;

namespace MusicWaffle.Desktop.Views;

internal partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }
    
    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        if (DataContext is MainViewModel vm)
        {
            //TODO: in theory this should make app "remember" the last window state (properly)
            WindowState = vm.SettingsService.Live.GUI.WindowState;
            
            if (!vm.SettingsService.Live.General.Initialized)
            {
                // first launch -> display welcome window
                new InitialSetup
                {
                    DataContext = new InitialSetupViewModel(vm.SettingsService.Live)
                }.ShowDialog(this);
            }
        }
    }
}