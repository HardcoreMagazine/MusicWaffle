using System;
using System.IO;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using MusicWaffle.Core.Diagnostics;
using MusicWaffle.Desktop.Services.Plugins;

namespace MusicWaffle.Desktop.Views.Components;

public partial class PluginsTab : UserControl
{
    public PluginsTab()
    {
        InitializeComponent();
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