using Avalonia.Controls;

namespace MusicWaffle.Desktop.Views;

internal partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    // protected override void OnClosed(EventArgs e)
    // {
    //     if (DataContext is MainViewModel mvm)
    //     {
    //         mvm.PlaybackState.DisposeBassPlayer();
    //     }
    //     
    //     base.OnClosed(e);
    // }
}