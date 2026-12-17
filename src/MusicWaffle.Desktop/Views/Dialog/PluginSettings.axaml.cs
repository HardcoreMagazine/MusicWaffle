using System;
using System.ComponentModel;
using System.IO;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using MusicWaffle.Desktop.ViewModels;
using MusicWaffle.Desktop.ViewModels.PluginSettings;
using MusicWaffle.Localization;

namespace MusicWaffle.Desktop.Views.Dialog;

/// <summary>
/// The settings page of one plugin ("Settings" button of the plugin row). The window is not modal:
/// the plugin may show its own dialogs while it is open. DataContext = the row of the plugin
/// </summary>
internal partial class PluginSettings : Window
{
    private static readonly string HomeDir = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
    
    private PluginSettings()
    {
        InitializeComponent();
    }

    public PluginSettings(PluginItemViewModel plugin) : this()
    {
        DataContext = plugin;
        Title = $"{plugin.Name} - {LocalizationManager.Instance["Common_Settings"]}";
        
        plugin.PropertyChanged += OnPluginPropertyChanged;
        Closed += (_, _) => plugin.PropertyChanged -= OnPluginPropertyChanged;
    }
    
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        
        if (e.Key == Key.Escape && !e.Handled)
        {
            e.Handled = true;
            Close();
        }
    }
    
    private void OnPluginPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        // the plugin was switched off (or has no page anymore): nothing is left to show
        if (e.PropertyName == nameof(PluginItemViewModel.HasSettings) && sender is PluginItemViewModel { HasSettings: false })
        {
            Dispatcher.Post(() =>
            {
                if (IsVisible)
                {
                    Close();
                }
            });
        }
    }
    
    private async void BrowseFolderOnClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: PluginFolderItemViewModel item })
        {
            var options = new FolderPickerOpenOptions
            {
                Title = LocalizationManager.Instance["Dialog_SelectFolder"],
                AllowMultiple = false,
                SuggestedStartLocation = await StorageProvider.TryGetFolderFromPathAsync(Directory.Exists(item.Value) ? item.Value : HomeDir)
            };
            var results = await StorageProvider.OpenFolderPickerAsync(options);
            if (results.Count > 0)
            {
                item.Value = results[0].Path.LocalPath;
            }
        }
    }
}