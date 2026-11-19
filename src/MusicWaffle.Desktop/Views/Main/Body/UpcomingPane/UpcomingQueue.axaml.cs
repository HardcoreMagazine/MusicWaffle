using System.Linq;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using MusicWaffle.Desktop.Models.Player;
using MusicWaffle.Desktop.Models.UI;
using MusicWaffle.Desktop.Services.Files;
using MusicWaffle.Desktop.Services.Plugins;
using MusicWaffle.Desktop.ViewModels.Dialog;
using MusicWaffle.Desktop.ViewModels.Main.Body;
using MusicWaffle.Desktop.Views.Dialog;
using MusicWaffle.Plugins.Models;

namespace MusicWaffle.Desktop.Views.Main.Body.UpcomingPane;

internal partial class UpcomingQueue : UserControl
{
    private Window Root => TopLevel.GetTopLevel(this) as Window;
    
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
            // nothing to save when the queue holds no local track (radio)
            var canSave = vm.Items.Any(x => x.Item is Track);
            var isTrack = item.Item is Track;
            menu.ShowPluginItems(MenuSlot.Queue, PluginMapper.ToMenuContext(MenuSlot.Queue, item.Item));
            foreach (var control in menu.Items.OfType<Control>())
            {
                switch (control.Name)
                {
                    case "QueueSavePlaylistSeparator" or "QueueSaveAsPlaylist":
                        control.IsVisible = canSave;
                        break;
                    case "QueueItemShowInFileManager":
                        control.IsVisible = isTrack;
                        break;
                    default:
                        break;
                }
            }
        }
    }

    private async void QueueMenuItemOnClick(object? sender, RoutedEventArgs e)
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
                case "QueueSaveAsPlaylist":
                    var dialog = new AddPlaylist
                    {
                        DataContext = new AddPlaylistViewModel(vm.PlaylistsDirectory, vm.GetPlaylistEntries())
                    };
                    await dialog.ShowDialog(Root);
                    break;
                case "QueueItemShowInFileManager":
                    await FileManagerService.RevealAsync(item.Item.Location);
                    break;
                default:
                    break;
            }
        }
    }
}