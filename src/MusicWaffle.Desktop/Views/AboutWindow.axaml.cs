using Avalonia.Controls;
using MusicWaffle.Localization;

namespace MusicWaffle.Desktop.Views;

internal partial class AboutWindow : Window
{
    public AboutWindow()
    {
        InitializeComponent();
        
        //TODO: see note in App.Axaml regarding 'System.Reflection.Assembly'
        // var appVersion = System.Reflection.Assembly.GetEntryAssembly()?.GetName().Version?.ToString(3) 
        //                  ?? "DEV_FAIL_BAD_VER_STRING";
        var appVersion = typeof(App).Assembly.GetName().Version!.ToString(3)
                         ?? "DEV_FAIL_BAD_VER_STRING";
        AppVersion.Text = $"{LocalizationManager.Instance["Message_Version"]} {appVersion}";
    }
}