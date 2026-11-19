using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Threading;
using MusicWaffle.Desktop.Views.Dialog;
using MusicWaffle.Localization;
using MusicWaffle.Plugins.Services;

namespace MusicWaffle.Desktop.Services.Plugins;

/// <summary>
/// Windows of one plugin. One window at a time for the whole application (the next waits), the windows belong to the main window.
/// A window that is open when the plugin is stopped is closed
/// </summary>
internal sealed class PluginUIService : IPluginUI, IDisposable
{
    // shared by all plugins: two modal windows on the same owner would fight for the focus
    private static readonly SemaphoreSlim DialogGate = new(1, 1);
    
    private readonly object _lock = new();
    private readonly List<PluginDialog> _open = [];
    private bool _disposed;
    
    public async Task ShowMessageAsync(string title, string message)
    {
        ArgumentNullException.ThrowIfNull(title);
        ArgumentNullException.ThrowIfNull(message);
        
        await ShowAsync(title, message, GetDefaultYes(), null, false, null).ConfigureAwait(false);
    }
    
    public async Task<bool> ConfirmAsync(string title, string message, string? yes = null, string? no = null)
    {
        ArgumentNullException.ThrowIfNull(title);
        ArgumentNullException.ThrowIfNull(message);
        
        var dialog = await ShowAsync(title, message, yes ?? GetDefaultYes(), no ?? GetDefaultNo(), false, null).ConfigureAwait(false);
        return dialog?.IsConfirmed ?? false;
    }
    
    public async Task<string?> PromptAsync(string title, string message, string? defaultValue = null)
    {
        ArgumentNullException.ThrowIfNull(title);
        ArgumentNullException.ThrowIfNull(message);
        
        var dialog = await ShowAsync(title, message, GetDefaultYes(), GetDefaultNo(), true, defaultValue).ConfigureAwait(false);
        return dialog is { IsConfirmed: true } ? dialog.Input : null;
    }
    
    /// <summary>
    /// Closes the windows that are still open: nobody is left to read the answer
    /// </summary>
    public void Dispose()
    {
        List<PluginDialog> open;
        lock (_lock)
        {
            _disposed = true;
            open = [.._open];
        }
        
        if (open.Count > 0)
        {
            Dispatcher.UIThread.Post(() =>
            {
                foreach (var dialog in open)
                {
                    dialog.Close();
                }
            });
        }
    }
    
    private static string GetDefaultYes() => LocalizationManager.Instance["Action_Confirm"];
    
    private static string GetDefaultNo() => LocalizationManager.Instance["Action_Cancel"];
    
    /// <summary>
    /// Null when the plugin was stopped before the window could be shown
    /// </summary>
    private async Task<PluginDialog?> ShowAsync(string title, string message, string yes, string? no, bool isPrompt, string? defaultInput)
    {
        await DialogGate.WaitAsync().ConfigureAwait(false);
        try
        {
            return await PluginUIThread.RunAsync(async () =>
            {
                lock (_lock)
                {
                    if (_disposed)
                    {
                        return null;
                    }
                }
                
                var dialog = new PluginDialog(title, message, yes, no, isPrompt, defaultInput);
                lock (_lock)
                {
                    _open.Add(dialog);
                }
                
                try
                {
                    await dialog.ShowAsync(GetOwner());
                }
                finally
                {
                    lock (_lock)
                    {
                        _open.Remove(dialog);
                    }
                }
                return dialog;
            }).ConfigureAwait(false);
        }
        finally
        {
            DialogGate.Release();
        }
    }
    
    private static Window? GetOwner()
    {
        var owner = (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow;
        return owner is { IsVisible: true } ? owner : null;
    }
}
