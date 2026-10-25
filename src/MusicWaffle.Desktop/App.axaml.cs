using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using MusicWaffle.Core.Database.Library;
using MusicWaffle.Core.Diagnostics;
using MusicWaffle.Desktop.Services;
using MusicWaffle.Desktop.Services.ThemeService.Engine;
using MusicWaffle.Desktop.ViewModels;
using MusicWaffle.Desktop.Views;
using MusicWaffle.Localization;

namespace MusicWaffle.Desktop;

internal partial class App : Application
{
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
        
        // load localizations
        LocalizationManager.Instance.Initialize(string.Empty);
        
        // load themes
        ThemeEngine.Initialize(string.Empty); //TODO theme and settings
        
        // initialize EFC/SQLite service ("cold" start may seem lag a system lag)
        Task.Run(() => LibraryManager.Instance);
        
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow
            {
                DataContext = new MainViewModel(),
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
                vm.PlayerService.Dispose();
                
                // AppSettings.Save();
                
                // var currentSession = vm.ExportPlayerSession();
                // PreferencesManager.Instance.Set("PlayerSession", currentSession);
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