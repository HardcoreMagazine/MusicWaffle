using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using MusicWaffle.Desktop.ViewModels;
using MusicWaffle.Localization;

namespace MusicWaffle.Desktop.Views.Dialog;

internal partial class InitialSetup : Window
{
    private readonly string _homeDirectory = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
    
    public InitialSetup()
    {
        InitializeComponent();
    }
    
    private void NextOnClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is InitialSetupViewModel vm)
        {
            if (vm.IsThirdStep)
            {
                vm.Settings.General.Initialized = true;
                vm.Settings.Player.DeepScanPaths = vm.Directories.ToArray();
                Close();
            }
            else
            {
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
                vm.Settings.General.Initialized = true;
                vm.Settings.Player.DeepScanPaths = vm.Directories.ToArray();
                base.OnClosing(e);
            }
        }
    }
    
    private async void AddOnClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is InitialSetupViewModel vm)
        {
            var folderPath = await PickFolderAsync(_homeDirectory);
            if (!string.IsNullOrEmpty(folderPath))
            {
                vm.Directories.Add(folderPath);
                vm.SelectedIndex = vm.Directories.Count - 1;
            }
        }
    }
    
    private async void OnEditClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is InitialSetupViewModel vm)
        {
            if (vm.SelectedIndex >= 0 && vm.SelectedIndex < vm.Directories.Count)
            {
                var currentPath = vm.Directories[vm.SelectedIndex];
                var startFolder = Directory.Exists(currentPath)
                    ? currentPath
                    : _homeDirectory;
                
                var folderPath = await PickFolderAsync(startFolder);
                if (!string.IsNullOrEmpty(folderPath))
                {
                    vm.Directories[vm.SelectedIndex] = folderPath;
                    vm.SelectedIndex = vm.SelectedIndex;
                }
            }
        }
    }
    
    private void OnRemoveClicked(object? sender, RoutedEventArgs e)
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
}