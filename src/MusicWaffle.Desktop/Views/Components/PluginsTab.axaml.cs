using System;
using System.IO;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using MusicWaffle.Core.Diagnostics;
using MusicWaffle.Desktop.Services.Plugins;
using MusicWaffle.Desktop.ViewModels;
using MusicWaffle.Desktop.Views.Dialog;

namespace MusicWaffle.Desktop.Views.Components;

public partial class PluginsTab : UserControl
{
    private PluginSettingsWindow? _pluginSettings;
    
    public PluginsTab()
    {
        InitializeComponent();
    }
    
    private void PluginSettingsBtnOnClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Control { DataContext: PluginItemViewModel plugin } && TopLevel.GetTopLevel(this) is Window owner)
        {
            if (_pluginSettings != null && ReferenceEquals(_pluginSettings.DataContext, plugin))
            {
                _pluginSettings.Activate();
                return;
            }
            
            // one window at a time: the settings of another plugin replace the open ones
            _pluginSettings?.Close();
            
            var window = new PluginSettingsWindow(plugin);
            window.Closed += (_, _) =>
            {
                if (ReferenceEquals(_pluginSettings, window))
                {
                    _pluginSettings = null;
                }
            };
            
            _pluginSettings = window;
            window.Show(owner);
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
            
            if (TopLevel.GetTopLevel(this) is { } topLevel)
            {
                await topLevel.Launcher.LaunchDirectoryInfoAsync(new DirectoryInfo(PluginManager.PluginsFolder));
            }
        }
        catch (Exception ex)
        {
            Log.Write(LogType.ERROR, $"[PluginsTab] Failed to open the plugins folder: '{ex.Message}'");
        }
    }
}