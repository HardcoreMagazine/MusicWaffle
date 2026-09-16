using Avalonia.Controls;

namespace MusicWaffle.Desktop.Views;

internal partial class AboutWindow : Window
{
    public AboutWindow()
    {
        InitializeComponent();
        
        var ver = System.Reflection.Assembly.GetEntryAssembly()?.GetName().Version;
        AppVersion.Text = $"{ver?.Major}.{ver?.Minor}.{ver?.Build}";
    }
}