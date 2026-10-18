using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using MusicWaffle.Desktop.Services;
using MusicWaffle.Desktop.ViewModels;
using MusicWaffle.Localization;

namespace MusicWaffle.Desktop.Views.Dialog;

internal partial class InitialSetup : Window
{
    private readonly string _homeDirectory = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
    private readonly StringComparer _scm = OperatingSystem.IsLinux() ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase;
    
    public InitialSetup()
    {
        InitializeComponent();
    }
    
    private async void NextBtnOnClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is InitialSetupViewModel vm)
        {
            if (vm.IsThirdStep)
            {
                CompleteSetup(vm);
                Close();
            }
            else
            {
                // if on a 2nd step && clicked "Next" -> run a deep scan, then increment step
                if (vm.CurrentStep + 1 == 3)
                {
                    vm.CanGoNext = false; // temporarily disable "next" button so the user doesn't panic / clicks more
                    await LibraryScannerService.DeepScanDirectories(vm.Directories.ToArray());
                    vm.CanGoNext = true; // enable button again
                }
                vm.CurrentStep += 1;
            }
        }
    }
    
    protected override void OnClosing(WindowClosingEventArgs e)
    {
        if (DataContext is InitialSetupViewModel vm)
        {
            if (!vm.IsThirdStep)
            {
                e.Cancel = true;
            }
            else
            {
                CompleteSetup(vm);
                base.OnClosing(e);
            }
        }
    }
    
    private async void AddBtnOnClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is InitialSetupViewModel vm)
        {
            var folderPath = await PickFolderAsync(_homeDirectory);
            if (!string.IsNullOrWhiteSpace(folderPath) && !vm.Directories.Contains(folderPath, _scm))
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
                var startFolder = Directory.Exists(currentPath)
                    ? currentPath
                    : _homeDirectory;
                
                var folderPath = await PickFolderAsync(startFolder);
                if (!string.IsNullOrWhiteSpace(folderPath) && !vm.Directories.Contains(folderPath, _scm))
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
    
    private void CompleteSetup(InitialSetupViewModel context)
    {
        context.Settings.Player.DeepScanPaths = context.Directories.ToArray();
        context.Settings.General.Initialized = true;
    }
}