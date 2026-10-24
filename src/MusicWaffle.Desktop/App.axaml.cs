using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using MusicWaffle.Desktop.Services.ThemeService.Engine;
using MusicWaffle.Desktop.ViewModels;
using MusicWaffle.Desktop.Views;

namespace MusicWaffle.Desktop;

internal partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }
    
    public override void OnFrameworkInitializationCompleted()
    {
        ThemeEngine.Initialize(string.Empty); //TODO theme and settings
        
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow
            {
                DataContext = new MainViewModel(),
            };
            
            desktop.ShutdownRequested += (_, _) =>
            {
                if (desktop.MainWindow.DataContext is MainViewModel vm)
                {
                    vm.PlayerService.Dispose();
                }
            };
        }
        
        base.OnFrameworkInitializationCompleted();

#if DEBUG
        this.AttachDevTools();
#endif
    }
}