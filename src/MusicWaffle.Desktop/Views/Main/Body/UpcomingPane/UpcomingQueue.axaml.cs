using System.Linq;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using MusicWaffle.Desktop.Models.UI;
using MusicWaffle.Desktop.ViewModels.Main.Body;

namespace MusicWaffle.Desktop.Views.Main.Body.UpcomingPane;

internal partial class UpcomingQueue : UserControl
{
    public UpcomingQueue()
    {
        InitializeComponent();
    }

    private void QueueItemOnDoubleClick(object? sender, TappedEventArgs e)
    {
        if (DataContext is QueueViewModel vm && (sender as Control)?.DataContext is QueueItem item)
        {
            vm.QueueSetActiveCommand.Execute(item);
        }
    }
    
    private void QueueContextMenuOnOpened(object? sender, RoutedEventArgs e)
    {
        if (DataContext is QueueViewModel vm && sender is ContextMenu { DataContext: QueueItem item } menu)
        {
            if (menu.Items.OfType<MenuItem>().FirstOrDefault(i => i.Name == "QueueItemStopAfter") is { } stopAfter)
            {
                // hides option if target is behind current active item
                stopAfter.IsVisible = vm.Items.IndexOf(item) >= vm.ActiveIndex;
            }
        }
    }

    private void QueueMenuItemOnClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is QueueViewModel vm && sender is MenuItem { DataContext: QueueItem item } menuItem)
        {
            switch (menuItem.Name)
            {
                // menu item is a part of DataTemplate, so `nameof(<x:Name_value>)` is not available
                case "QueueItemPlayNow":
                    vm.QueuePlayNowCommand.Execute(item);
                    break;
                case "QueueItemSkip":
                    vm.QueueSkipItemCommand.Execute(item);
                    break;
                case "QueueItemStopAfter":
                    vm.QueueStopAfterItemCommand.Execute(item);
                    break;
                case "QueueItemLocateInSource":
                    vm.QueueLocateOnDiskCommand.Execute(item);
                    break;
                default:
                    break;
            }
        }
    }

}