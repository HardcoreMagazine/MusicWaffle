using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using MusicWaffle.Core.Database;
using MusicWaffle.Desktop.Services;
using MusicWaffle.Desktop.Services.ThemeService.Engine;
using MusicWaffle.Desktop.ViewModels;
using MusicWaffle.Desktop.Views;
using MusicWaffle.Localization;
using System;
using MusicWaffle.Core.Diagnostics;
using MusicWaffle.Desktop.Models.Player;

namespace MusicWaffle.Desktop;

public partial class App : Application
{
    private static AppSettingsService AppSettings { get; set; }
    
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }
    
    public override void OnFrameworkInitializationCompleted()
    {
        // initialize logger service
        
        //TODO: low: this option seem to give inconsistent results: one time I get correct Ver., others - version of Avalonia (12.1.1)
        // var appVersion = System.Reflection.Assembly.GetEntryAssembly()!.GetName().Version!.ToString(3);
        // so maybe this can fix it [further testing is required]
        var appVersion = typeof(App).Assembly.GetName().Version!.ToString(3);
        Log.Init(appVersion);
        
        // then copy app assets to special %appdata% folder (if asset folder exists it won't be copied)
        DynamicAssetsManagementService.SeedDefaultAssets();
        
        // initialize settings service BEFORE initializing localization && theme engine
        AppSettings = new AppSettingsService();
        
        // initialize localization && save locale setting
        AppSettings.Current.General.LocaleCode = LocalizationManager.Instance.Initialize(AppSettings.Current.General.LocaleCode);
        AppSettings.Apply(AppSettings.Current);
        
        // initialize theme engine
        // ThemeEngine must be initialized BEFORE the app renders, and AFTER the app itself is initialized
        ThemeEngine.Initialize(AppSettings.Current.General.ThemeName);
        
        //TODO: med: 'no image found' cover art placeholder instead of just plain app logo 
        
        //TODO: low: first launch welcome screen popup
        
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            // force-reset last player session [debug|testing only]
            //PreferencesManager.Instance.Set("PlayerSession", new PlayerSession());
            
            // PlayerSession is loaded on boot && saved on shutdown
            var previousSession = PreferencesManager.Instance.Get("PlayerSession", new PlayerSession());
            desktop.MainWindow = new MainWindow
            {
                DataContext = new MainViewModel(previousSession, AppSettings),
            };
            
            desktop.ShutdownRequested += (_, _) =>
            {
                //TODO: low: add popup here giving instructions on how to report the issue
                PerformSafeShutdown();
            };
            
            // handle all unexpected / unhandled exceptions
            //TODO: low: collect info on which exceptions should be ignored and which should trigger shutdown
            //--right now most severe exceptions are handled inside methods/classes that call/use them,
            //--but in case of unexpected events a proper categorization is needed
            AppDomain.CurrentDomain.UnhandledException += (s, e) => 
            {
                Log.Write(LogType.FATAL, $"Unhandled Exception: {e.ExceptionObject}");
                PerformSafeShutdown();
            };
            
#if DEBUG
            // access dev tools by clicking F12
            desktop.MainWindow.AttachDevTools();
#endif
        }
        
        base.OnFrameworkInitializationCompleted();
    }
    
    private void PerformSafeShutdown()
    {
        try
        {
            if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop 
                && desktop.MainWindow?.DataContext is MainViewModel vm)
            {
                vm.Player.DisposeBassPlayer();
                
                AppSettings.Save();
                
                var currentSession = vm.ExportPlayerSession();
                PreferencesManager.Instance.Set("PlayerSession", currentSession);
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