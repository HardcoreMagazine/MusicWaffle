using System;
using System.IO;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using MusicWaffle.Core.Diagnostics;
using MusicWaffle.Desktop.Services.Library;
using MusicWaffle.Desktop.ViewModels;
using MusicWaffle.Desktop.Views.Dialog;

namespace MusicWaffle.Desktop.Views.Main;

internal partial class HeaderMenu : UserControl
{
    private Window Root => TopLevel.GetTopLevel(this) as Window;
    private static Window? _settingsWindow = null;
    private static Window? _aboutWindow = null;
    
    public HeaderMenu()
    {
        InitializeComponent();
    }
    
    private void SettingsBtnOnClick(object? sender, RoutedEventArgs e)
    {
        // if window is not initialized -> initialize
        if (_settingsWindow == null)
        {
            if (Root.DataContext is MainViewModel vm)
            {
                _settingsWindow = new SettingsWindow
                {
                    DataContext = new SettingsViewModel(vm.SettingsService)
                };
                
                _settingsWindow.Show(Root);
                _settingsWindow.Closed += (_, _) => _settingsWindow = null;
            }
            else
            {
                Log.Write(LogType.CRIT, "[Avalonia.HeaderMenu] Failed to initialize SettingsWindow: ParentWindow is null or bad ViewModel");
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
        Root.Close();
    }
    
    private void AboutBtnOnClick(object? sender, RoutedEventArgs e)
    {
        // if window is not initialized -> initialize
        if (_aboutWindow == null)
        {
            _aboutWindow = new AboutWindow();
            _aboutWindow.Show(Root);
            _aboutWindow.Closed += (_, _) => _aboutWindow = null;
        }
        else
        {
            // otherwise - window initialized -> bring window up-front
            _aboutWindow.Activate();
        }
    }
    
    private async void OpenLogsOnClick(object? sender, RoutedEventArgs e)
    {
        var directory = new DirectoryInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MusicWaffle", "Logs"));
        if (directory.Exists)
        {
            await Root.Launcher.LaunchDirectoryInfoAsync(directory);
        }
    }
    
    private async void DeepScanFoldersBtnOnClick(object? sender, RoutedEventArgs e)
    {
        if (Root.DataContext is MainViewModel vm && sender is MenuItem menuItem)
        {
            var dialog = new Confirm("Dialog_ConfirmAction", "Message_DeepScanFolders");
            if (await dialog.ShowDialog<bool>(Root))
            {
                // no second scan while this one runs
                menuItem.IsEnabled = false;
                
                // playback is paused for the duration of the scan
                var wasPlaying = vm.PlayerService.Playing;
                vm.PlayerService.Playing = false;
                
                await LibraryScannerService.DeepScanDirectories(vm.SettingsService.Live.Player.DeepScanPaths.ToArray());
                
                if (wasPlaying)
                {
                    vm.PlayerService.Playing = true;
                }
                menuItem.IsEnabled = true;
            }
        }
    }
}