using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using MusicWaffle.Desktop.Services.Library;
using MusicWaffle.Desktop.ViewModels.Dialog;
using MusicWaffle.Localization;

namespace MusicWaffle.Desktop.Views.Dialog;

public partial class InitialSetup : Window
{
    private static readonly StringComparer SCM = OperatingSystem.IsLinux() ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase;
    private static readonly string HomeDir = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
    
    public InitialSetup()
    {
        InitializeComponent();
    }
    
    protected override void OnClosing(WindowClosingEventArgs e)
    {
        if (DataContext is InitialSetupViewModel vm)
        {
            if (vm.IsSecondStep || vm.IsThirdStep)
            {
                vm.Settings.Player.DeepScanPaths = vm.Directories.ToList();
            }
            vm.Settings.General.Initialized = true;
        }
        base.OnClosing(e);
    }
    
    private async void AddBtnOnClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is InitialSetupViewModel vm)
        {
            var folderPath = await PickFolderAsync(HomeDir);
            if (!string.IsNullOrWhiteSpace(folderPath) && !vm.Directories.Contains(folderPath, SCM))
            {
                vm.Directories.Add(folderPath);
                vm.SelectedIndex = vm.Directories.Count - 1;
            }
        }
    }

    private async void EditBtnOnClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is InitialSetupViewModel vm)
        {
            var index = vm.SelectedIndex;
            if (index >= 0 && index < vm.Directories.Count)
            {
                var currentPath = vm.Directories[index];
                var startFolder = Directory.Exists(currentPath) ? currentPath : HomeDir;
                var folderPath = await PickFolderAsync(startFolder);
                if (!string.IsNullOrWhiteSpace(folderPath) && !vm.Directories.Contains(folderPath, SCM))
                {
                    vm.Directories[index] = folderPath;
                }
            }
        }
    }

    private void RemoveBtnOnClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is InitialSetupViewModel vm)
        {
            var index = vm.SelectedIndex;
            if (index >= 0 && index < vm.Directories.Count)
            {
                vm.Directories.RemoveAt(index);
                vm.SelectedIndex = vm.Directories.Count > 0 
                    ? Math.Min(index, vm.Directories.Count - 1) 
                    : -1;
            }
        }
    }
    
    private void SkipBtnOnClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is InitialSetupViewModel vm)
        {
            vm.Settings.General.Initialized = true;
        }
        Close();
    }
    
    private async void NextBtnOnClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is InitialSetupViewModel vm)
        {
            if (vm.IsThirdStep)
            {
                Close(); // the setup is saved in 'OnClosing'
            }
            else
            {
                // going from the 2nd step to the 3rd: run a deep scan first
                if (vm.CurrentStep + 1 == 3)
                {
                    // disable the location buttons while the scan runs
                    AddLocationBtn.IsEnabled = false;
                    EditLocationBtn.IsEnabled = false;
                    RemoveLocationBtn.IsEnabled = false;
                    // disable "Next" as well, so that the user does not click it again during the scan
                    vm.CanGoNext = false;
                    
                    await LibraryScannerService.DeepScanDirectoriesAsync(vm.Directories.ToArray());
                    
                    // the scan is done: enable "Next" again
                    vm.CanGoNext = true;
                    // the location buttons stay disabled: there is no way back to this step
                }
                vm.CurrentStep += 1;
            }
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
        return results.Count > 0 ? results[0].Path.LocalPath : null;
    }
}