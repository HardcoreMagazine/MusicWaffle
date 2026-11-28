using System;
using System.Diagnostics;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using MusicWaffle.Core.Database.Library;
using MusicWaffle.Core.Database.Preferences;
using MusicWaffle.Core.Diagnostics;
using MusicWaffle.Desktop.Models.Player;
using MusicWaffle.Desktop.Services.App;
using MusicWaffle.Desktop.Services.Files;
using MusicWaffle.Desktop.Services.Plugins;
using MusicWaffle.Desktop.Services.ThemeService.Engine;
using MusicWaffle.Desktop.ViewModels;
using MusicWaffle.Desktop.Views;
using MusicWaffle.Localization;

namespace MusicWaffle.Desktop;

internal partial class App : Application
{
    public static bool RestartOnExit { get; set; }
    
    private static SettingsService SettingsService;
    private static PluginManager PluginManager;
    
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
        // (first run: the language of the system when the app has it; next runs: the one the user saved)
        var localeChange = SettingsService.GetLiveSnapshot();
        
        localeChange.General.LocaleCode = 
            LocalizationManager.Instance.Initialize(SettingsService.Live.General.LocaleCode, !SettingsService.Live.General.Initialized);
        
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
            PluginManager = new PluginManager(SettingsService);
            
            var lastSession = PreferencesManager.Instance.Get("PlayerSession", new ActiveSession());
            desktop.MainWindow = new MainWindow
            {
                DataContext = new MainViewModel(SettingsService, PluginManager, lastSession),
            };
            
            // plugins load in the background: the window does not wait for them
            Task.Run(() => PluginManager.StartAsync());
            
            // drives that are plugged in or out: the rows of their files are dimmed or restored
            DriveMonitorService.Start();
            
            desktop.ShutdownRequested += (_, _) =>
            {
                PerformSafeShutdown(desktop);
            };
            
            TaskScheduler.UnobservedTaskException += (_, e) =>
            {
                Log.Write(LogType.ERROR, $"[App] Unobserved task exception: {e.Exception}");
                e.SetObserved();
            };
            
            Dispatcher.UnhandledException += (_, e) =>
            {
                Log.Write(LogType.ERROR, $"[App] Unhandled UI exception: {e.Exception}");
                e.Handled = true;
            };
            
            AppDomain.CurrentDomain.UnhandledException += (s, e) => 
            {
                //TODO: low: add popup here giving instructions on how to report the issue
                Log.Write(LogType.FATAL, $"[App] Unhandled Exception: {e.ExceptionObject}");
                PerformSafeShutdown(desktop, 1);
            };
        }
        
        base.OnFrameworkInitializationCompleted();

#if DEBUG
        this.AttachDevTools();
#endif
    }
    
    private void PerformSafeShutdown(IClassicDesktopStyleApplicationLifetime desktop, int exitCode = 0)
    {
        try
        {
            if (desktop.MainWindow?.DataContext is MainViewModel vm)
            {
                var currentSession = vm.ExportActiveSession();
                PreferencesManager.Instance.Set("PlayerSession", currentSession);
                
                SettingsService.Save();
                
                // plugins stop first: they may still use the player
                Task.Run(() => PluginManager.StopAsync()).GetAwaiter().GetResult();
                
                vm.PlayerService.Dispose(); // DISPOSE NOT OPTIONAL, BASS RUNS ON C/C++
            }
        }
        catch (Exception ex)
        {
            Log.Write(LogType.ERROR, $"[App] Error during safe shutdown cleanup: {ex.Message}");
        }
        finally
        {
            try
            {
                // restart: the new instance starts only after everything is saved
                if (RestartOnExit && !string.IsNullOrEmpty(Environment.ProcessPath))
                {
                    Process.Start(Environment.ProcessPath);
                }
            }
            finally
            {
                Environment.Exit(exitCode);
            }
        }
    }
}