using System;
using Avalonia.Controls;
using Avalonia.Interactivity;
using MusicWaffle.Desktop.ViewModels.Dialog;

namespace MusicWaffle.Desktop.Views.Dialog;

public partial class TrackTrimmer : Window
{
    public TrackTrimmer()
    {
        InitializeComponent();
    }

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        // the title-bar X is locked together with the buttons
        if (DataContext is TrackTrimmerViewModel { IsBusy: true })
        {
            e.Cancel = true;
        }
        base.OnClosing(e);
    }
    
    protected override void OnClosed(EventArgs e)
    {
        base.OnClosed(e);
        (DataContext as TrackTrimmerViewModel)?.Dispose();
    }
    
    private async void PreviewBtnOnClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is TrackTrimmerViewModel vm)
        {
            await vm.TogglePreviewAsync();
        }
    }
    
    private void TimeBoxOnLostFocus(object? sender, RoutedEventArgs e)
    {
        (DataContext as TrackTrimmerViewModel)?.NormalizeTexts();
    }
    
    private async void ApplyBtnOnClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is TrackTrimmerViewModel vm && await vm.TrimAsync())
        {
            Close();
        }
    }
    
    private void CancelBtnOnClick(object? sender, RoutedEventArgs e)
    {
        Close();
    }
}