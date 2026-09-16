using Avalonia.Controls;
using Avalonia.Interactivity;
using MusicWaffle.Core.Diagnostics;
using MusicWaffle.Desktop.ViewModels;

namespace MusicWaffle.Desktop.Views.Main;

public partial class Header : UserControl
{
    private Window ParentWindow => TopLevel.GetTopLevel(this) as Window;
    
    // only 1 instance of special windows is allowed at the time
    private static Window? _settingsWindow;
    private static Window? _aboutWindow;
    
    public Header()
    {
        InitializeComponent();
    }
    
    private void AboutMenuOnClick(object? sender, RoutedEventArgs e)
    {
        // if window is not initialized -> initialize
        if (_aboutWindow == null)
        {
            _aboutWindow = new AboutWindow();
            
            _aboutWindow.Show(ParentWindow);
            
            _aboutWindow.Closed += (_, _) => _aboutWindow = null;
        }
        else
        {
            // otherwise - window initialized -> bring window up-front
            _aboutWindow.Activate();
        }
    }
    
    private void SettingsBtnOnClick(object? sender, RoutedEventArgs e)
    {
        // if window is not initialized -> initialize
        if (_settingsWindow == null)
        {
            if (ParentWindow?.DataContext is MainViewModel mvm)
            {
                _settingsWindow = new SettingsWindow(mvm.AppSettingsService);
                
                _settingsWindow.Show(ParentWindow);
                
                _settingsWindow.Closed += (_, _) => _settingsWindow = null;
            }
            else
            {
                Core.Diagnostics.Log.Write(LogType.FATAL, 
                    "[Avalonia.SettingsWindow] Failed to initialize SettingsWindow: ParentWindow is null or bad ViewModel");
            }
        }
        else
        {
            // otherwise - window initialized -> bring window up-front
            _settingsWindow.Activate();
        }
    }

    private void ExitBtnOnClick(object? sender, RoutedEventArgs e)
    {
        ParentWindow.Close();
    }
}