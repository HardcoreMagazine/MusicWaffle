using System;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace MusicWaffle.Desktop.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    private void CloseBtnOnClick(object? sender, RoutedEventArgs e)
    {
        //TODO: proper shutdown logic (save current settings and then close) - would require implementing 'Core'
        Environment.Exit(0);
    }

    private void MaximizeBtnOnClick(object? sender, RoutedEventArgs e)
    {
        WindowState = WindowState == WindowState.Normal 
            ? WindowState.Maximized 
            : WindowState.Normal;
    }

    private void MinimizeBtnOnClick(object? sender, RoutedEventArgs e)
    {
        WindowState = WindowState.Minimized;
    }
}