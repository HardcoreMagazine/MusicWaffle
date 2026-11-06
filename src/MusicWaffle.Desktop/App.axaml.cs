using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using MusicWaffle.Core.Database.Library;
using MusicWaffle.Core.Database.Preferences;
using MusicWaffle.Core.Diagnostics;
using MusicWaffle.Desktop.Models.Player;
using MusicWaffle.Desktop.Services;
using MusicWaffle.Desktop.Services.ThemeService.Engine;
using MusicWaffle.Desktop.ViewModels;
using MusicWaffle.Desktop.Views;
using MusicWaffle.Localization;

namespace MusicWaffle.Desktop;

internal partial class App : Application
{
    private SettingsService SettingsService;
    
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }
    
    public override void OnFrameworkInitializationCompleted()
    {
        // initialize logger service first
        Log.Init(typeof(App).Assembly.GetName().Version!.ToString(3));
        
        // seed application assets to [appdata system folder]
        DynamicAssetsManagementService.SeedDefaultAssets();
        
        // initialize settings service
        SettingsService = new SettingsService();
        
        // load localizations && refresh preferred locale
        var localeChange = SettingsService.GetLiveSnapshot();
        localeChange.General.LocaleCode = LocalizationManager.Instance.Initialize(SettingsService.Live.General.LocaleCode);
        if (localeChange.General.LocaleCode != SettingsService.Live.General.LocaleCode)
        {
            SettingsService.Apply(localeChange, true, false, false);
            SettingsService.Save();
        }
        
        // load themes
        ThemeEngine.Initialize(SettingsService.Live.General.ThemeName);
        
        // warmup SQLite service for faster access (otherwise - cold-reading may seem like a system lag)
        Task.Run(() => LibraryManager.Instance);
        
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var lastSession = PreferencesManager.Instance.Get("PlayerSession", new ActiveSession());
            desktop.MainWindow = new MainWindow
            {
                DataContext = new MainViewModel(SettingsService, lastSession),
            };
            
            desktop.ShutdownRequested += (_, _) =>
            {
                //TODO: low: add popup here giving instructions on how to report the issue
                PerformSafeShutdown(desktop);
            };
            
            // handle all unexpected / unhandled exceptions
            //TODO: low: collect info on which exceptions should be ignored and which should trigger shutdown
            //--right now most severe exceptions are handled inside methods/classes that call/use them,
            //--but in case of unexpected events a proper categorization is needed
            AppDomain.CurrentDomain.UnhandledException += (s, e) => 
            {
                Log.Write(LogType.FATAL, $"Unhandled Exception: {e.ExceptionObject}");
                PerformSafeShutdown(desktop);
            };
        }
        
        base.OnFrameworkInitializationCompleted();

#if DEBUG
        this.AttachDevTools();
#endif
    }
    
    private void PerformSafeShutdown(IClassicDesktopStyleApplicationLifetime desktop)
    {
        try
        {
            if (desktop.MainWindow?.DataContext is MainViewModel vm)
            {
                var currentSession = vm.ExportActiveSession();
                PreferencesManager.Instance.Set("PlayerSession", currentSession);
                
                SettingsService.Save();
                
                vm.PlayerService.Dispose(); // DISPOSE NOT OPTIONAL, BASS RUNS ON C/C++
            }
        }
        catch (Exception ex)
        {
            try
            {
                Log.Write(LogType.ERROR, $"Error during safe shutdown cleanup: {ex.Message}");
            }
            catch
            {
                // ignored
            }
        }
        finally
        {
            Environment.Exit(0);
        }
    }
}