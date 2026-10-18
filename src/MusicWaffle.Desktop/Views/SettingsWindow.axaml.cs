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
using Avalonia.Threading;
using MusicWaffle.Core.Diagnostics;
using MusicWaffle.Desktop.Services;
using MusicWaffle.Desktop.ViewModels;
using MusicWaffle.Desktop.Views.Dialog;
using MusicWaffle.Localization;

namespace MusicWaffle.Desktop.Views;

internal partial class SettingsWindow : Window
{
    private Window ParentWindow => GetTopLevel(this) as Window;
    
    private readonly string _homeDirectory = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
    private readonly StringComparer _scm = OperatingSystem.IsLinux() ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase;
    
    public SettingsWindow(AppSettingsService appSettings)
    {
        InitializeComponent();
        
        var vm = new SettingsViewModel(appSettings);
        DataContext = vm;
        
        _keyCaptureTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(5000)
        };
        
        _keyCaptureTimer.Tick += KeyCaptureTimeout;
        
        Closing += (_, _) =>
        {
            _keyCaptureTimer.Stop();
            vm.ClearRebind();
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
    
    private async void OnRestartRequested()
    {
        try
        {
            var restartNow = await new Confirm("Dialog_RestartRequired", 
                    "Message_RestartRequired", "Action_RestartNow", "Action_RestartLater")
                .ShowDialog<bool>(ParentWindow!);
            
            if (restartNow)
            {
                // try to start a new process on background
                var processPath = Environment.ProcessPath;
                if (!string.IsNullOrEmpty(processPath))
                {
                    Process.Start(processPath);
                }
                 
                // then, regardless if new start was successful -> shut down current instance
                if (Application.Current!.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
                {
                    // cast shutdown spell upon current instance
                    desktop.Shutdown(); 
                    // mustn't use 'environment.exit' as it keeps demons in our memory
                }
            }
        }
        catch (Exception ex)
        {
            Log.Write(LogType.ERROR, $"[Avalonia.SettingsWindow] Reboot dialog error: '{ex.Message}'");
        }
    }
    
    private async void ResetInterfaceBtnOnClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is SettingsViewModel vm)
        {
            var dialog = new Confirm("Dialog_ConfirmAction", "Message_ResetInterface");
            
            if (await dialog.ShowDialog<bool>(ParentWindow))
            {
                vm.ResetInterfaceToDefaultsCommand.Execute(e);
                
                OnRestartRequested();
            }
        }
    }
    
    private async void ResetBtnOnClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is SettingsViewModel vm)
        {
            var dialog = new Confirm("Dialog_ConfirmAction", "Message_ResetAppSettings");
            
            if (await dialog.ShowDialog<bool>(ParentWindow))
            {
                vm.ResetToDefaultsCommand.Execute(e);
                
                OnRestartRequested();
            }
        }
    }
    
    private void ApplyBtnOnClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is SettingsViewModel vm)
        {
            if (_keyCaptureTimer.IsEnabled)
            {
                KeyCaptureTimeout(null, EventArgs.Empty);
            }
            
            vm.ApplySnapshotCommand.Execute(e);
        }
    }
    
    private void CancelBtnOnClick(object? sender, RoutedEventArgs e)
    {
        Close();
    }
    
    private void OnTabSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        // if user switches tab while hotkey rebind is ongoing -> stop rebind procedure
        if (e.Source == sender && DataContext is SettingsViewModel vm)
        {
            _keyCaptureTimer.Stop();
            vm.ClearRebind();
        }
    }
    
    private async void AddScanPathBtnOnClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is SettingsViewModel vm)
        {
            var folderPath = await PickFolderAsync(_homeDirectory);
            if (!string.IsNullOrWhiteSpace(folderPath) && !vm.Snapshot.Player.DeepScanPaths.Contains(folderPath, _scm))
            {
                vm.Snapshot.Player.DeepScanPaths = vm.Snapshot.Player.DeepScanPaths
                    .Append(folderPath)
                    .ToArray();
                
                vm.SelectedScanPathIndex = vm.Snapshot.Player.DeepScanPaths.Length - 1;
            }
        }
    }
    
    private async void EditScanPathBtnOnClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is SettingsViewModel vm)
        {
            var index = vm.SelectedScanPathIndex;
            if (index >= 0 && index < vm.Snapshot.Player.DeepScanPaths.Length)
            {
                var currentPath = vm.Snapshot.Player.DeepScanPaths[index];
                var startFolder = Directory.Exists(currentPath)
                    ? currentPath
                    : _homeDirectory;
                
                var folderPath = await PickFolderAsync(startFolder);
                if (!string.IsNullOrWhiteSpace(folderPath) && !vm.Snapshot.Player.DeepScanPaths.Contains(folderPath, _scm))
                {
                    vm.Snapshot.Player.DeepScanPaths[index] = folderPath;
                }
            }
        }
    }
    
    private void RemoveScanPathBtnOnClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is SettingsViewModel vm)
        {
            var index = vm.SelectedScanPathIndex;
            if (index >= 0 && index < vm.Snapshot.Player.DeepScanPaths.Length)
            {
                var tempPaths = vm.Snapshot.Player.DeepScanPaths.ToList();
                tempPaths.RemoveAt(index);
                vm.Snapshot.Player.DeepScanPaths = tempPaths.ToArray();
                
                vm.SelectedScanPathIndex = vm.Snapshot.Player.DeepScanPaths.Length > 0 
                    ? Math.Min(index, vm.Snapshot.Player.DeepScanPaths.Length - 1) 
                    : -1;
            }
        }
    }
    
    private async Task<string?> PickFolderAsync(string defaultPath)
    {
        var options = new FolderPickerOpenOptions
        {
            Title = LocalizationManager.Instance["Message_SelectFolder"],
            AllowMultiple = false,
            SuggestedStartLocation = await StorageProvider.TryGetFolderFromPathAsync(defaultPath)
        };
        var results = await StorageProvider.OpenFolderPickerAsync(options);
        return results.Count > 0 
            ? results[0].Path.LocalPath 
            : null;
    }
}