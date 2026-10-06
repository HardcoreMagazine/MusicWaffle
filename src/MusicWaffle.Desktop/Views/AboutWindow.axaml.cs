using Avalonia.Controls;
using MusicWaffle.Localization;

namespace MusicWaffle.Desktop.Views;

internal partial class AboutWindow : Window
{
    public AboutWindow()
    {
        InitializeComponent();
        
        var appVersion = System.Reflection.Assembly.GetEntryAssembly()?.GetName().Version?.ToString(3) 
                         ?? "DEV_FAIL_BAD_VER_STRING";
        AppVersion.Text = $"{LocalizationManager.Instance["Message_Version"]} {appVersion}";
    }
}