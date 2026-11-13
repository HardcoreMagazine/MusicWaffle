using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using MusicWaffle.Desktop.Services;
using MusicWaffle.Desktop.Services.Library;
using MusicWaffle.Desktop.ViewModels.Dialog;
using MusicWaffle.Localization;

namespace MusicWaffle.Desktop.Views.Dialog;

public partial class InitialSetup : Window
{
    private readonly string _homeDirectory = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
    private readonly StringComparer _scm = OperatingSystem.IsLinux() ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase;
    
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
                var startFolder = Directory.Exists(currentPath) ? currentPath : _homeDirectory;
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
                Close(); // CompleteSetup(...) is called inside 'OnClosing'
            }
            else
            {
                // if on a 2nd step && clicked "Next" -> run a deep scan, then increment step
                if (vm.CurrentStep + 1 == 3)
                {
                    // temporarily disable control buttons
                    AddLocationBtn.IsEnabled = false;
                    EditLocationBtn.IsEnabled = false;
                    RemoveLocationBtn.IsEnabled = false;
                    // temporarily disable "next" button so the user doesn't panic / clicks more
                    vm.CanGoNext = false;
                    
                    await LibraryScannerService.DeepScanDirectories(vm.Directories.ToArray());
                    
                    // restore functionality
                    vm.CanGoNext = true;
                    // don't bother with other buttons - there is no 'go back' option
                }
                vm.CurrentStep += 1;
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
        return results.Count > 0 ? results[0].Path.LocalPath : null;
    }
}