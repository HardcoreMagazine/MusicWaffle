using System;
using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using MusicWaffle.Core.Diagnostics;
using MusicWaffle.Desktop.ViewModels;
using MusicWaffle.Desktop.Views.Popup;

namespace MusicWaffle.Desktop.Views;

public partial class SettingsWindow : Window
{
    private Window? ParentWindow => GetTopLevel(this) as Window;
    
    public SettingsWindow()
    {
        InitializeComponent();
        DataContext = new SettingsViewModel();
    }
    
    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);

        if (DataContext is SettingsViewModel vm)
        {
            vm.RestartRequested -= OnRestartRequested;
            vm.RestartRequested += OnRestartRequested;
        }
    }

    private async void OnRestartRequested()
    {
        try
        {
            if (ParentWindow != null)
            {
                var restartNow = await new RestartDialog().ShowDialog<bool>(ParentWindow);
                if (restartNow)
                {
                    var processPath = Environment.ProcessPath;
                    if (!string.IsNullOrEmpty(processPath))
                    {
                        Process.Start(processPath);
                        
                        if (Application.Current!.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
                        {
                            // cast shutdown spell upon current instance
                            desktop.Shutdown(); 
                            // mustn't use 'environment.exit' as it keeps demons in our memory
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Core.Diagnostics.Log.Write(LogType.ERROR, $"[Avalonia.SettingsWindow] Reboot popup error: '{ex.Message}'");
        }
    }
}