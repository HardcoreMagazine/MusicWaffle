using System;
using System.IO;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using MusicWaffle.Desktop.ViewModels.Dialog;
using MusicWaffle.Localization;

namespace MusicWaffle.Desktop.Views.Dialog;

public partial class TrackFileConverter : Window
{
    private static readonly string HomeDir = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
    
    public TrackFileConverter()
    {
        InitializeComponent();
    }
    
    protected override void OnClosing(WindowClosingEventArgs e)
    {
        // the title-bar X is locked together with the buttons
        if (DataContext is TrackFileConverterViewModel { IsBusy: true })
        {
            e.Cancel = true;
        }
        base.OnClosing(e);
    }
    
    private async void BrowseBtnOnClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is TrackFileConverterViewModel vm)
        {
            var startDir = Directory.Exists(vm.OutputDirectory) ? vm.OutputDirectory : HomeDir;
            var options = new FolderPickerOpenOptions
            {
                Title = LocalizationManager.Instance["Dialog_SelectFolder"],
                AllowMultiple = false,
                SuggestedStartLocation = await StorageProvider.TryGetFolderFromPathAsync(startDir)
            };
            var results = await StorageProvider.OpenFolderPickerAsync(options);
            if (results.Count > 0)
            {
                vm.OutputDirectory = results[0].Path.LocalPath;
            }
        }
    }
    
    private async void ConvertBtnOnClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is TrackFileConverterViewModel vm)
        {
            if (await vm.ConvertAsync())
            {
                Close();
            }
        }
    }
    
    private void CancelBtnOnClick(object? sender, RoutedEventArgs e)
    {
        Close();
    }
}