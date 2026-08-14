using Avalonia.Controls;

namespace MusicWaffle.Desktop.Views;

public partial class WindowBase : Window
{
    public WindowBase()
    {
        InitializeComponent();
    }
    
    public void MinimizeWindow(Window w)
    {
        w.WindowState = WindowState.Minimized;
    }

    public void MaximizeWindow(Window w)
    {
        w.WindowState = w.WindowState == WindowState.Normal
            ? WindowState.Maximized 
            : WindowState.Normal;
    }

    public void CloseWindow(Window w)
    {
        //TODO: proper shutdown logic (save current settings and then close) - would require implementing 'Core'
        w.Close();
    }
}