using System;
using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Interactivity;
using MusicWaffle.Core.Diagnostics;
using MusicWaffle.Desktop.Services;
using MusicWaffle.Desktop.ViewModels;
using MusicWaffle.Desktop.Views.Popup;
using MusicWaffle.Localization;
using ConfirmDialog = MusicWaffle.Desktop.Views.Dialog.ConfirmDialog;
using RestartRequested = MusicWaffle.Desktop.Views.Dialog.RestartRequested;

namespace MusicWaffle.Desktop.Views;

internal partial class SettingsWindow : Window
{
    private Window ParentWindow => GetTopLevel(this) as Window;
    
    public SettingsWindow(AppSettingsService appSettings)
    {
        InitializeComponent();
        DataContext = new SettingsViewModel(appSettings);
    }
    
    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);

        if (DataContext is SettingsViewModel vm)
        {
            // in case user delays restart several times
            vm.RestartRequested -= OnRestartRequested;
            vm.RestartRequested += OnRestartRequested;
        }
    }
    
    private async void OnRestartRequested()
    {
        try
        {
            var restartNow = await new RestartRequested().ShowDialog<bool>(ParentWindow!);
            if (restartNow)
            {
                // try to start a new process on background
                var processPath = Environment.ProcessPath;
                if (!string.IsNullOrEmpty(processPath))
                {
                    Process.Start(processPath);
                }
                 
                // then, regardless if new start was successful -> shut down current instance
                if (Application.Current!.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
                {
                    // cast shutdown spell upon current instance
                    desktop.Shutdown(); 
                    // mustn't use 'environment.exit' as it keeps demons in our memory
                }
            }
        }
        catch (Exception ex)
        {
            Core.Diagnostics.Log.Write(LogType.ERROR, $"[Avalonia.SettingsWindow] Reboot popup error: '{ex.Message}'");
        }
    }
    
    private async void ResetInterfaceBtnOnClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is SettingsViewModel svm)
        {
            var dialog = new ConfirmDialog(LocalizationManager.Instance["ResetInterface"], LocalizationManager.Instance["ResetInterfaceText"]);

            if (await dialog.ShowDialog<bool>(ParentWindow))
            {
                svm.ResetInterfaceToDefaultsCommand.Execute(e);
            }
        }
    }

    private async void ResetBtnOnClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is SettingsViewModel svm)
        {
            var dialog = new ConfirmDialog(LocalizationManager.Instance["ResetInterface"], LocalizationManager.Instance["ResetInterfaceText"]);

            if (await dialog.ShowDialog<bool>(ParentWindow))
            {
                svm.ResetToDefaultsCommand.Execute(e);
            }
        }
    }
    
    private void ApplyBtnOnClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is SettingsViewModel svm)
        {
            svm.ApplySnapshotCommand.Execute(e);
        }
    }
    
    private void CancelBtnOnClick(object? sender, RoutedEventArgs e)
    {
        Close();
    }
}