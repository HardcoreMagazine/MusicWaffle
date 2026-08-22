using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using MusicWaffle.Desktop.ViewModels;

namespace MusicWaffle.Desktop.Views;

internal partial class MainWindow : Window
{
    private const string DefaultTitle = "MusicWaffle";
    private TreeViewItem? SelectedTreeViewItem;
    
    public MainWindow()
    {
        InitializeComponent();
    }

    private void AboutMenuOnClick(object? sender, RoutedEventArgs e)
    {
        new AboutWindow().Show(this);
    }
    
    private void SettingsBtnOnClick(object? sender, RoutedEventArgs e)
    {
        new SettingsWindow().Show(this);
    }

    private void ExitBtnOnClick(object? sender, RoutedEventArgs e)
    {
        Close(); //TODO: proper shutdown on close
    }

    private void MainTableOnDoubleClick(object? sender, TappedEventArgs e)
    {
        // on table row double click:
        var row = (e.Source as Visual)?.FindAncestorOfType<TreeDataGridRow>(includeSelf: true);
        if (row?.DataContext is Models.Track item && DataContext is MainViewModel vm)
        {
            // call method inside ViewModel:
            vm.MainTableRowOnDoubleClick(item);
        }
    }
    
    private void QueueItemOnDoubleClick(object? sender, TappedEventArgs e)
    {
        var container = (e.Source as Visual)?.FindAncestorOfType<Grid>(includeSelf: true);
        if (container?.DataContext is Models.Track track && DataContext is MainViewModel vm)
        {
            vm.QueueItemOnDoubleClick(track);
        }
    }

    private void TreeViewItemOnClick(object? sender, TappedEventArgs e)
    {
        var item = (e.Source as Visual)?.FindAncestorOfType<TreeViewItem>(includeSelf: true);
        if (item is not null)
        {
            // skip root group items ("All","<Home>",...) (with no ancestor)
            var isRootGroupItem = item.FindAncestorOfType<TreeViewItem>(includeSelf: false) is null;
            if (!isRootGroupItem)
            {
                SelectedTreeViewItem?.Classes.Remove("active-tree-item");
                item.Classes.Add("active-tree-item");

                SelectedTreeViewItem = item;
                
                // update window title to currently selected node name
                Title = item.Header is string suffix 
                    ? $"{DefaultTitle} - {suffix}" 
                    : DefaultTitle;
            }
        }
    }
    
    private void ProgressBarSliderOnPointerMoved(object? sender, PointerEventArgs e)
    {
        var track = ProgressBarSlider.FindDescendantOfType<Track>();
        if (track != null)
        {
            var thumbWidth = track.Thumb?.Bounds.Width ?? 0;
            var usableWidth = track.Bounds.Width - thumbWidth;
            if (usableWidth > 0)
            {
                var pos = e.GetPosition(track);
                var adjustedX = pos.X - (thumbWidth / 2);
                var ratio = Math.Clamp(adjustedX / usableWidth, 0, 1);

                // calculate next X pos for SeekPopup
                var hoverValue = ProgressBarSlider.Minimum + ratio * (ProgressBarSlider.Maximum - ProgressBarSlider.Minimum);
                // :including ProgressBarSlider ticks
                hoverValue = Math.Round(hoverValue / ProgressBarSlider.TickFrequency) * ProgressBarSlider.TickFrequency;
                // note: this is not a single formula due to readability issues.

                SeekPopup.HorizontalOffset = pos.X - (track.Bounds.Width / 2);
                SeekPopupText.Text = Services.TimeConverterService.DoubleToTimeString(hoverValue);
            }
        }
    }
}