using Avalonia.Controls;
using MusicWaffle.Localization;

namespace MusicWaffle.Desktop.Views;

public partial class AboutWindow : Window
{
    public AboutWindow()
    {
        InitializeComponent();
        
        var appVersion = typeof(App).Assembly.GetName().Version!.ToString(3);
        AppVersion.Text = $"{LocalizationManager.Instance["Message_Version"]} {appVersion}";
    }
}