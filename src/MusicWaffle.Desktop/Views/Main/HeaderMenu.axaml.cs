using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using CommunityToolkit.Mvvm.Messaging;
using MusicWaffle.Core.Audio;
using MusicWaffle.Core.Diagnostics;
using MusicWaffle.Desktop.Models.Messages;
using MusicWaffle.Desktop.Services.GUI;
using MusicWaffle.Desktop.Services.Library;
using MusicWaffle.Desktop.Services.Plugins;
using MusicWaffle.Desktop.ViewModels;
using MusicWaffle.Desktop.ViewModels.Dialog;
using MusicWaffle.Desktop.Views.Dialog;
using MusicWaffle.Localization;
using MusicWaffle.Plugins.Models;

namespace MusicWaffle.Desktop.Views.Main;

internal partial class HeaderMenu : UserControl
{
    private const string IssuesUrl = "https://github.com/HardcoreMagazine/MusicWaffle/issues";
    private static readonly string LogsPath = 
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MusicWaffle", "Logs");
    private Window Root => TopLevel.GetTopLevel(this) as Window;
    private static Window? _settingsWindow = null;
    private static Window? _aboutWindow = null;
    private static Window? _searchWindow = null;
    
    public HeaderMenu()
    {
        InitializeComponent();
    }
    
    public void FocusSearchBox()
    {
        HeaderSearchBox.FocusAndSelectAll();
    }
    
    private async void AddFilesBtnOnClick(object? sender, RoutedEventArgs e)
    {
        if (sender is MenuItem menuItem)
        {
            var options = new FilePickerOpenOptions
            {
                Title = LocalizationManager.Instance["Dialog_SelectAudioFile"],
                AllowMultiple = true,
                FileTypeFilter = 
                [
                    new FilePickerFileType(LocalizationManager.Instance["Setting_SupportedFormats"])
                    {
                        Patterns = SupportedFormats.Audio.Select(x => $"*{x}").ToArray()
                    }
                ]
            };
            
            var files = await Root.StorageProvider.OpenFilePickerAsync(options);
            if (files.Count > 0)
            {
                // no second run while this one works
                menuItem.IsEnabled = false;
                try
                {
                    var infos = files.Select(x => new FileInfo(x.Path.LocalPath)).ToArray();
                    
                    // new files are added, changed files are updated, the files the library holds as they are stay untouched
                    var tracks = await Task.Run(() => TrackManagerService.GetByLocations(infos));
                    if (tracks.Count > 0)
                    {
                        // the tables on screen are snapshots: ask them to reload
                        WeakReferenceMessenger.Default.Send(new Messages.LibraryChanged());
                    }
                }
                finally
                {
                    menuItem.IsEnabled = true;
                }
            }
        }
    }
    
    private void RefreshBtnOnClick(object? sender, RoutedEventArgs e)
    {
        WeakReferenceMessenger.Default.Send(new Messages.RefreshRequested());
    }
    
    private void SettingsBtnOnClick(object? sender, RoutedEventArgs e)
    {
        OpenSettings(false);
    }
    
    private void ManagePluginsBtnOnClick(object? sender, RoutedEventArgs e)
    {
        OpenSettings(true);
    }
    
    private void PluginsMenuOnSubmenuOpened(object? sender, RoutedEventArgs e)
    {
        // the event also comes up from the submenus of the plugin items: those must not be rebuilt while they are open
        if (ReferenceEquals(e.Source, PluginsMenu))
        {
            var count = PluginsMenu.ShowPluginItems(MenuSlot.PluginsMenu, new MenuContext { Slot = MenuSlot.PluginsMenu });
            PluginsMenuSeparator.IsVisible = count > 0;
        }
    }
    
    private void OpenSettings(bool showPlugins)
    {
        // if window is not initialized -> initialize
        if (_settingsWindow == null)
        {
            if (Root.DataContext is MainViewModel vm)
            {
                _settingsWindow = new SettingsWindow
                {
                    DataContext = new SettingsViewModel(vm.SettingsService, vm.PluginManager)
                };
                
                _settingsWindow.Show(Root);
                _settingsWindow.Closed += (_, _) => _settingsWindow = null;
            }
        }
        else
        {
            // otherwise - window initialized -> bring window up-front
            _settingsWindow.Activate();
        }
        
        if (showPlugins && _settingsWindow is SettingsWindow settings)
        {
            settings.ShowPluginsTab();
        }
    }
    
    private void ExitBtnOnClick(object? sender, RoutedEventArgs e)
    {
        Root.Close();
    }
    
    private void AboutBtnOnClick(object? sender, RoutedEventArgs e)
    {
        // if window is not initialized -> initialize
        if (_aboutWindow == null)
        {
            _aboutWindow = new AboutWindow();
            _aboutWindow.Show(Root);
            _aboutWindow.Closed += (_, _) => _aboutWindow = null;
        }
        else
        {
            // otherwise - window initialized -> bring window up-front
            _aboutWindow.Activate();
        }
    }
    
    private async void OpenLogsOnClick(object? sender, RoutedEventArgs e)
    {
        var directory = new DirectoryInfo(LogsPath);
        if (directory.Exists)
        {
            await Root.Launcher.LaunchDirectoryInfoAsync(directory);
        }
    }
    
    private async void OnlineHelpBtnOnClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            if (!await Root.Launcher.LaunchUriAsync(new Uri(IssuesUrl)))
            {
                Log.Write(LogType.ERROR, $"[HeaderMenu] Failed to open '{IssuesUrl}'");
            }
        }
        catch (Exception ex)
        {
            Log.Write(LogType.ERROR, $"[HeaderMenu] Failed to open '{IssuesUrl}': '{ex.Message}'");
        }
    }
    
    private async void DeepScanFoldersBtnOnClick(object? sender, RoutedEventArgs e)
    {
        if (Root.DataContext is MainViewModel vm && sender is MenuItem menuItem)
        {
            var dialog = new Confirm("Dialog_ConfirmAction", "Message_DeepScanFolders");
            if (await dialog.ShowDialog<bool>(Root))
            {
                // no second scan while this one runs
                menuItem.IsEnabled = false;
                
                // playback is paused for the duration of the scan
                var wasPlaying = vm.PlayerService.Playing;
                vm.PlayerService.Playing = false;
                
                await LibraryScannerService.DeepScanDirectoriesAsync(vm.SettingsService.Live.Player.DeepScanPaths.ToArray());
                
                // the tables on screen are snapshots: ask them to reload (an open folder too)
                WeakReferenceMessenger.Default.Send(new Messages.LibraryChanged());
                
                if (wasPlaying)
                {
                    vm.PlayerService.Playing = true;
                }
                menuItem.IsEnabled = true;
            }
        }
    }
    
    private void HeaderSearchBoxOnGotFocus(object? sender, RoutedEventArgs e)
    {
        // field names are suggested in the language of the app (it can change while the app runs)
        if (Root.DataContext is MainViewModel vm)
        {
            HeaderSearchBox.Options = SearchOptionsService.Create(vm.SettingsService.Live.General.LocaleCode);
        }
    }

    private void HeaderSearchBoxOnSubmitted(object? sender, EventArgs e)
    {
        OpenSearch(HeaderSearchBox.Text);
    }

    private void HeaderSearchBoxOnEscaped(object? sender, EventArgs e)
    {
        HeaderSearchBox.Text = string.Empty;
    }

    private void SearchBtnOnClick(object? sender, RoutedEventArgs e)
    {
        OpenSearch(null);
    }

    private void OpenSearch(string? text)
    {
        if (_searchWindow == null)
        {
            if (Root.DataContext is MainViewModel vm)
            {
                _searchWindow = new Search
                {
                    DataContext = new SearchViewModel(vm.SettingsService, text)
                };
                _searchWindow.Show(Root);
                _searchWindow.Closed += (_, _) => _searchWindow = null;
            }
        }
        else
        {
            // window exists: the typed text goes in, then the window comes up-front
            if (!string.IsNullOrWhiteSpace(text) && _searchWindow.DataContext is SearchViewModel svm)
            {
                svm.QueryText = text;
            }
            _searchWindow.Activate();
        }
    }
}