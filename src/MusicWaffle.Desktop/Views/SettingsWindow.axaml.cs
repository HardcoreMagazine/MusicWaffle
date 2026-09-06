using System;
using System.Diagnostics;
using Avalonia.Controls;
using MusicWaffle.Desktop.ViewModels;
using MusicWaffle.Desktop.Views.Popup;

namespace MusicWaffle.Desktop.Views;

public partial class SettingsWindow : Window
{
    private Window? ParentWindow => GetTopLevel(this) as Window;
    
    public SettingsWindow()
    {
        InitializeComponent();
        DataContext = new SettingsViewModel(); // set manually because 'auto-binding' doesn't work here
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
                        Environment.Exit(0);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            //TODO error logging?
        }
    }
}