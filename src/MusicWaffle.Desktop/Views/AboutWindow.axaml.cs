using Avalonia.Controls;
using MusicWaffle.Localization;

namespace MusicWaffle.Desktop.Views;

internal partial class AboutWindow : Window
{
    public AboutWindow()
    {
        InitializeComponent();
        
        var ver = System.Reflection.Assembly.GetEntryAssembly()?.GetName().Version;
        AppVersion.Text = $"{LocalizationManager.Instance["Version"]} {ver?.Major}.{ver?.Minor}.{ver?.Build}";
    }
}