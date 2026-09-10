using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using MusicWaffle.Core.Database;
using MusicWaffle.Desktop.Models;
using MusicWaffle.Desktop.Services.ThemeService.Engine;
using MusicWaffle.Desktop.ViewModels;
using MusicWaffle.Desktop.Views;

namespace MusicWaffle.Desktop;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        // ThemeEngine must be initialized BEFORE the app renders, and AFTER the app itself is initialized
        ThemeEngine.Initialize(); 
        
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            // force-reset last player session [debug|testing only]
            //PreferencesManager.Instance.Set("PlayerSession", new PlayerSession());
            
            // PlayerSession is loaded on boot && saved on shutdown
            desktop.MainWindow = new MainWindow
            {
                DataContext = new MainViewModel(PreferencesManager.Instance.Get("PlayerSession", new PlayerSession())),
            };
            
            desktop.ShutdownRequested += (_, _) =>
            {
                if (desktop.MainWindow?.DataContext is MainViewModel mvm)
                {
                    PreferencesManager.Instance.Set("PlayerSession", mvm.ExportPlayerSession());
                    mvm.Player.DisposeBassPlayer();
                }
            };
            
#if DEBUG
            // access dev tools by clicking F12
            desktop.MainWindow.AttachDevTools();
#endif
        }

        base.OnFrameworkInitializationCompleted();
    }
}