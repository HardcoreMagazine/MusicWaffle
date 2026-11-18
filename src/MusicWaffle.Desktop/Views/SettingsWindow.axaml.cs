using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using MusicWaffle.Core.Diagnostics;
using MusicWaffle.Desktop.Services.Plugins;
using MusicWaffle.Desktop.ViewModels;
using MusicWaffle.Desktop.Views.Dialog;
using MusicWaffle.Localization;

namespace MusicWaffle.Desktop.Views;

public partial class SettingsWindow : Window
{
    private readonly string _homeDirectory = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
    private readonly StringComparer _scm = OperatingSystem.IsLinux() ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase;
    private Window ParentWindow => GetTopLevel(this) as Window;
    
    public SettingsWindow()
    {
        InitializeComponent();
        
        _keyCaptureTimer.Tick += KeyCaptureTimeout;
        
        Closing += (_, _) =>
        {
            _keyCaptureTimer.Stop();
            ClearRebind();
        };
    }
    
    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (DataContext is SettingsViewModel vm)
        {
            // in case user delays restart several times
            vm.RestartRequested -= OnRestartRequested;
            vm.RestartRequested += OnRestartRequested;
        }
    }
    
    private void OnTabSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        // if user switches tab while hotkey rebind is ongoing -> stop rebind procedure
        // (e.Source check: SelectionChanged also bubbles up from combo boxes inside the tabs)
        if (DataContext is SettingsViewModel vm && e.Source == sender)
        {
            _keyCaptureTimer.Stop();
            ClearRebind();
        }
    }
    
    private async void OnRestartRequested()
    {
        try
        {
            var restartDialog = new Confirm("Dialog_RestartRequired", "Message_RestartRequired", 
                "Action_RestartNow", "Action_RestartLater");
            if (await restartDialog.ShowDialog<bool>(ParentWindow))
            {
                App.RestartOnExit = true; // notify App that restart is required
                if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
                {
                    desktop.TryShutdown(); 
                }
            }
        }
        catch (Exception ex)
        {
            Log.Write(LogType.ERROR, $"[SettingsWindow] Reboot dialog error: '{ex.Message}'");
        }
    }
    
    private async Task<string?> PickFolderAsync(string defaultPath)
    {
        var options = new FolderPickerOpenOptions
        {
            Title = LocalizationManager.Instance["Dialog_SelectFolder"],
            AllowMultiple = false,
            SuggestedStartLocation = await StorageProvider.TryGetFolderFromPathAsync(defaultPath)
        };
        var results = await StorageProvider.OpenFolderPickerAsync(options);
        return results.Count > 0 
            ? results[0].Path.LocalPath 
            : null;
    }
    
    private async void ResetInterfaceBtnOnClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is SettingsViewModel vm)
        {
            var dialog = new Confirm("Dialog_ConfirmAction", "Message_ResetInterface");
            if (await dialog.ShowDialog<bool>(ParentWindow))
            {
                vm.ResetGUIToDefaultsCommand.Execute(null);
            }
        }
    }

    private async void AddScanPathBtnOnClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is SettingsViewModel vm)
        {
            var folderPath = await PickFolderAsync(_homeDirectory);
            if (!string.IsNullOrWhiteSpace(folderPath) && !vm.Snapshot.Player.DeepScanPaths.Contains(folderPath, _scm))
            {
                vm.Snapshot.Player.DeepScanPaths = [.. vm.Snapshot.Player.DeepScanPaths, folderPath];
                vm.SelectedScanPathIndex = vm.Snapshot.Player.DeepScanPaths.Count - 1;
            }
        }
    }

    private async void EditScanPathBtnOnClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is SettingsViewModel vm)
        {
            var idx = vm.SelectedScanPathIndex;
            if (idx >= 0 && idx < vm.Snapshot.Player.DeepScanPaths.Count)
            {
                var currentPath = vm.Snapshot.Player.DeepScanPaths[idx];
                var startFolder = Directory.Exists(currentPath)
                    ? currentPath
                    : _homeDirectory;
                
                var folderPath = await PickFolderAsync(startFolder);
                if (!string.IsNullOrWhiteSpace(folderPath) && !vm.Snapshot.Player.DeepScanPaths.Contains(folderPath, _scm))
                {
                    var tempPaths = vm.Snapshot.Player.DeepScanPaths.ToArray();
                    tempPaths[idx] = folderPath;
                    vm.Snapshot.Player.DeepScanPaths = tempPaths.ToList();
                    
                    vm.SelectedScanPathIndex = idx;
                }
            }
        }
    }

    private void RemoveScanPathBtnOnClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is SettingsViewModel vm)
        {
            var idx = vm.SelectedScanPathIndex;
            if (idx >= 0 && idx < vm.Snapshot.Player.DeepScanPaths.Count)
            {
                var tempPaths = vm.Snapshot.Player.DeepScanPaths.ToList();
                tempPaths.RemoveAt(idx);
                vm.Snapshot.Player.DeepScanPaths = tempPaths.ToList();
                
                vm.SelectedScanPathIndex = vm.Snapshot.Player.DeepScanPaths.Count > 0 
                    ? Math.Min(idx, vm.Snapshot.Player.DeepScanPaths.Count - 1) 
                    : -1;
            }
        }
    }

    private async void PlaylistsDirectoryBtnOnClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is SettingsViewModel vm)
        {
            var current = vm.Snapshot.General.PlaylistsDirectory;
            var folderPath = await PickFolderAsync(Directory.Exists(current) ? current : _homeDirectory);
            if (!string.IsNullOrWhiteSpace(folderPath))
            {
                vm.Snapshot.General.PlaylistsDirectory = folderPath;
            }
        }
    }
    
    private async void OpenPluginsFolderBtnOnClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            if (!Directory.Exists(PluginManager.PluginsFolder))
            {
                // additional safeguard in case user decides to delete plugins folder on runtime
                Directory.CreateDirectory(PluginManager.PluginsFolder);
            }
            await Launcher.LaunchDirectoryInfoAsync(new DirectoryInfo(PluginManager.PluginsFolder));
        }
        catch (Exception ex)
        {
            Log.Write(LogType.ERROR, $"[SettingsWindow] Failed to open the plugins folder: '{ex.Message}'");
        }
    }
    
    private async void ResetBtnOnClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is SettingsViewModel vm)
        {
            var dialog = new Confirm("Dialog_ConfirmAction", "Message_ResetAppSettings");
            
            if (await dialog.ShowDialog<bool>(ParentWindow))
            {
                vm.ResetBasicToDefaultsCommand.Execute(null);
            }
        }
    }

    private void ApplyBtnOnClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is SettingsViewModel vm)
        {
            // pending hotkey capture must land in the snapshot before it is applied
            if (_keyCaptureTimer.IsEnabled)
            {
                KeyCaptureTimeout(null, EventArgs.Empty);
            }
            
            vm.ApplySnapshotCommand.Execute(null);
        }
    }

    private void CancelBtnOnClick(object? sender, RoutedEventArgs e)
    {
        Close();
    }

}