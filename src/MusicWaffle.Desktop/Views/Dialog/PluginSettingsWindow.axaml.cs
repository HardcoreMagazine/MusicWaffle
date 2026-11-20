using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Input;
using MusicWaffle.Desktop.ViewModels;
using MusicWaffle.Localization;

namespace MusicWaffle.Desktop.Views.Dialog;

/// <summary>
/// The settings page of one plugin ("Settings" button of the plugin row). The window is not modal:
/// the plugin may show its own dialogs while it is open. DataContext = the row of the plugin
/// </summary>
internal partial class PluginSettingsWindow : Window
{
    private PluginSettingsWindow()
    {
        InitializeComponent();
    }

    public PluginSettingsWindow(PluginItemViewModel plugin) : this()
    {
        DataContext = plugin;
        Title = $"{plugin.Name} - {LocalizationManager.Instance["Plugins_Settings"]}";
        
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
}