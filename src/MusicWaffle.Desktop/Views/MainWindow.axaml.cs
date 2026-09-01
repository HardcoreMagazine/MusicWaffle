using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using MusicWaffle.Desktop.ViewModels;
using MusicWaffle.Desktop.ViewModels.FileManagement;

namespace MusicWaffle.Desktop.Views;

internal partial class MainWindow : Window
{
    //TODO get rid of code-behind; refactor (split) main view (axaml) into 3 chunks; use command relays
    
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
                if (item.Header is Grid grid) // plain TreeViewItem
                {
                    var textBlock = grid.Children.OfType<TextBlock>().FirstOrDefault();
                    if (textBlock != null)
                    {
                        Title = $"{DefaultTitle} - {textBlock.Text}";
                    }
                }
                else // TreeViewItem from nav tree
                {
                    if (item.Header is FileNodeViewModel node)
                    {
                        Title = $"{DefaultTitle} - {node.Name}";
                    }
                    else
                    {
                        // neither
                        Title = DefaultTitle;
                    }
                }
            }
        }
    }
    
    private void ProgressBarSliderOnPointerMoved(object? sender, PointerEventArgs e)
    {
        var sliderTrack = ProgressBarSlider.FindDescendantOfType<Track>();
        if (sliderTrack != null)
        {
            var thumbWidth = sliderTrack.Thumb?.Bounds.Width ?? 0;
            var usableWidth = sliderTrack.Bounds.Width - thumbWidth;
            if (usableWidth > 0)
            {
                var pos = e.GetPosition(sliderTrack);
                var adjustedX = pos.X - (thumbWidth / 2);
                var ratio = Math.Clamp(adjustedX / usableWidth, 0, 1);

                // calculate next X pos for SeekPopup
                var hoverValue = ProgressBarSlider.Minimum + ratio * (ProgressBarSlider.Maximum - ProgressBarSlider.Minimum);
                // :including ProgressBarSlider ticks
                hoverValue = Math.Round(hoverValue / ProgressBarSlider.TickFrequency) * ProgressBarSlider.TickFrequency;
                // note: this is not a single formula due to readability issues.
                
                SeekPopup.HorizontalOffset = pos.X - (sliderTrack.Bounds.Width / 2);
                SeekPopupText.Text = Services.TimeConverterService.DoubleToTimeString(hoverValue);
            }
        }
    }
}