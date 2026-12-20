using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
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
    private PointerPressedEventArgs? _dragPress;
    private Point _dragOrigin;
    private IReadOnlyList<QueueItem> _dragRows = [];
    
    public UpcomingQueue()
    {
        InitializeComponent();
        QueueList.AddHandler(PointerPressedEvent, QueueListOnPointerPressed, RoutingStrategies.Tunnel);
        QueueList.AddHandler(PointerMovedEvent, QueueListOnPointerMoved, RoutingStrategies.Tunnel);
        // moving from a row to the next one is a leave + an enter (not an over), so both show the line
        QueueList.AddHandler(DragDrop.DragEnterEvent, QueueListOnDragOver);
        QueueList.AddHandler(DragDrop.DragOverEvent, QueueListOnDragOver);
        QueueList.AddHandler(DragDrop.DragLeaveEvent, QueueListOnDragLeave);
        QueueList.AddHandler(DragDrop.DropEvent, QueueListOnDrop);
        // the menu is set up before it opens (see QueueListOnContextRequested)
        QueueList.AddHandler(ContextRequestedEvent, QueueListOnContextRequested, RoutingStrategies.Tunnel);
    }

    private void QueueItemOnDoubleClick(object? sender, TappedEventArgs e)
    {
        if (DataContext is QueueViewModel vm && (sender as Control)?.DataContext is QueueItem item)
        {
            vm.QueueSetActiveCommand.Execute(item);
        }
    }
    
    private void QueueListOnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Delete && DataContext is QueueViewModel vm && GetSelection() is { Count: > 0 } selection)
        {
            e.Handled = true;
            vm.QueueRemoveItemsCommand.Execute(selection);
        }
    }
    
    private void QueueListOnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        _dragPress = null;
        var point = e.GetCurrentPoint(QueueList);
        if (point.Properties.IsLeftButtonPressed && e.KeyModifiers == KeyModifiers.None && RowOf(e.Source) is { DataContext: QueueItem item })
        {
            // the list collapses a selection to the pressed row as the button goes down: the rows to drag are the selection from before
            var selection = GetSelection();
            _dragRows = selection.Count > 1 && selection.Contains(item)
                ? selection
                : [item];
            _dragOrigin = point.Position;
            _dragPress = e;
        }
    }
    
    private async void QueueListOnPointerMoved(object? sender, PointerEventArgs e)
    {
        if (QueueDropLine.IsVisible)
        {
            // what is left of a drag that ended outside of the list
            HideDropLine();
        }
        
        if (_dragPress is { } press)
        {
            var point = e.GetCurrentPoint(QueueList);
            if (!point.Properties.IsLeftButtonPressed)
            {
                _dragPress = null;
            }
            else
            {
                if (Math.Abs(point.Position.X - _dragOrigin.X) > 4 || Math.Abs(point.Position.Y - _dragOrigin.Y) > 4)
                {
                    _dragPress = null;
                    var rows = _dragRows;
                    // the press has collapsed the selection: back to the rows that are dragged
                    SelectRows(rows);
                    var data = new DataTransfer();
                    data.Add(DataTransferItem.Create(QueueDragData.Format, new QueueDragData(rows)));
                    await DragDrop.DoDragDropAsync(press, data, DragDropEffects.Move);
                    HideDropLine();
                }
            }
        }
    }
    
    private void QueueListOnDragOver(object? sender, DragEventArgs e)
    {
        // rows of the table (tracks) and rows of this queue; anything else is not accepted
        var accepted = e.DataTransfer.Contains(TableDragData.Format) || e.DataTransfer.Contains(QueueDragData.Format);
        if (accepted && GetDropPosition(e) is { } place)
        {
            e.DragEffects = DragDropEffects.Move;
            ShowDropLine(place.Y);
            AutoScroll(e);
        }
        else
        {
            e.DragEffects = DragDropEffects.None;
            HideDropLine();
        }
        e.Handled = true;
    }
    
    private void QueueListOnDragLeave(object? sender, DragEventArgs e)
    {
        // the pointer moving from a row to the next one raises it too: the line goes only when the pointer is out of the list
        if (!new Rect(QueueList.Bounds.Size).Contains(e.GetPosition(QueueList)))
        {
            HideDropLine();
        }
    }
    
    private void QueueListOnDrop(object? sender, DragEventArgs e)
    {
        HideDropLine();
        e.DragEffects = DragDropEffects.None;
        if (DataContext is QueueViewModel vm && GetDropPosition(e) is { } place)
        {
            if (e.DataTransfer.TryGetValue(QueueDragData.Format) is { } queueDrag)
            {
                vm.MoveItems(queueDrag.Items, place.Index);
                SelectRows(queueDrag.Items);
                e.DragEffects = DragDropEffects.Move;
            }
            else
            {
                if (e.DataTransfer.TryGetValue(TableDragData.Format) is { } tableDrag)
                {
                    vm.InsertItems(tableDrag.Items, place.Index);
                    e.DragEffects = DragDropEffects.Move;
                }
            }
        }
        e.Handled = true;
    }
    
    /// <summary>
    /// Sets the menu of the row up before it opens: items hidden after it was shown leave its first showing with the size of all of them
    /// </summary>
    private void QueueListOnContextRequested(object? sender, ContextRequestedEventArgs e)
    {
        // the menu is a part of the row template: the row is found from the source of the request
        var owner = (e.Source as Visual)?.GetSelfAndVisualAncestors().OfType<Control>().FirstOrDefault(x => x.ContextMenu != null);
        if (DataContext is QueueViewModel vm && owner is { ContextMenu: { } menu, DataContext: QueueItem item })
        {
            // the menu acts on the selection when the item is a part of it
            var targets = GetTargets(item);
            var multi = targets.Count > 1;
            // nothing to save when the queue (or the selection) holds no local track (radio)
            var canSave = !multi && vm.Items.Any(x => x.Item is Track);
            var canSaveSelected = multi && targets.Any(x => x.Item is Track);
            var isTrack = item.Item is Track;
            menu.ShowPluginItems(MenuSlot.Queue, PluginMapper.ToMenuContext(MenuSlot.Queue, targets.Select(x => x.Item).ToList()));
            foreach (var control in menu.Items.OfType<Control>())
            {
                switch (control.Name)
                {
                    case "QueueItemPlayNow" or "QueueItemStopAfter" or "QueueItemLocateInSource" or "QueueFileSeparator":
                        control.IsVisible = !multi;
                        break;
                    case "QueueSavePlaylistSeparator":
                        control.IsVisible = canSave || canSaveSelected;
                        break;
                    case "QueueSaveAsPlaylist":
                        control.IsVisible = canSave;
                        break;
                    case "QueueSaveSelectedAsPlaylist":
                        control.IsVisible = canSaveSelected;
                        break;
                    case "QueueItemShowInFileManager":
                        control.IsVisible = !multi && isTrack;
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
                // the menu item is part of a DataTemplate, so nameof() of its x:Name is not available: the name is matched as a string
                case "QueueItemPlayNow":
                    vm.QueuePlayNowCommand.Execute(item);
                    break;
                case "QueueItemSkip":
                    vm.QueueRemoveItemsCommand.Execute(GetTargets(item));
                    break;
                case "QueueItemStopAfter":
                    vm.QueueStopAfterItemCommand.Execute(item);
                    break;
                case "QueueItemLocateInSource":
                    vm.QueueLocateOnDiskCommand.Execute(item);
                    break;
                case "QueueSaveAsPlaylist" or "QueueSaveSelectedAsPlaylist":
                    // the selected items, or the whole queue
                    var entries = menuItem.Name == "QueueSaveSelectedAsPlaylist"
                        ? vm.GetPlaylistEntries(GetTargets(item))
                        : vm.GetPlaylistEntries();
                    var dialog = new AddPlaylist
                    {
                        DataContext = new AddPlaylistViewModel(vm.PlaylistsDirectory, entries)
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
    
    /// <summary>
    /// The selected rows in the order of the queue ("SelectedItems" is in the order of selection)
    /// </summary>
    private IReadOnlyList<QueueItem> GetSelection()
    {
        if (DataContext is QueueViewModel vm && QueueList.SelectedItems is { Count: > 0 } selected)
        {
            var set = selected.OfType<QueueItem>().ToHashSet();
            return vm.Items.Where(set.Contains).ToList();
        }
        return [];
    }
    
    /// <summary>
    /// The rows a menu opened on a row acts on: the selection when the row is a part of it, else the row alone
    /// </summary>
    private IReadOnlyList<QueueItem> GetTargets(QueueItem clicked)
    {
        var selection = GetSelection();
        return selection.Count > 1 && selection.Contains(clicked)
            ? selection
            : [clicked];
    }
    
    private void SelectRows(IReadOnlyList<QueueItem> rows)
    {
        if (QueueList.SelectedItems is { } selected)
        {
            selected.Clear();
            foreach (var row in rows)
            {
                selected.Add(row);
            }
        }
    }
    
    /// <summary>
    /// Where a drop at the pointer inserts: the index in the queue (in front of the row under the upper half of the pointer, behind the row
    /// under the lower half, at the end when the pointer is not over a row) and the place of the line, from the top of the queue box
    /// </summary>
    private DropPosition? GetDropPosition(DragEventArgs e)
    {
        if (DataContext is QueueViewModel vm && QueueDropLine.GetVisualParent() is { } box)
        {
            if (RowOf(e.Source) is { DataContext: QueueItem row } container)
            {
                var index = vm.Items.IndexOf(row);
                if (index >= 0)
                {
                    var after = e.GetPosition(container).Y >= container.Bounds.Height / 2;
                    var y = container.TranslatePoint(new Point(0, after ? container.Bounds.Height : 0), box)?.Y ?? 0;
                    return new DropPosition(after ? index + 1 : index, y);
                }
            }
            
            var last = vm.Items.Count > 0 ? QueueList.ContainerFromIndex(vm.Items.Count - 1) : null;
            var bottom = last?.TranslatePoint(new Point(0, last.Bounds.Height), box)?.Y ?? 0;
            return new DropPosition(vm.Items.Count, bottom);
        }
        return null;
    }
    
    private void ShowDropLine(double y)
    {
        QueueDropLine.Margin = new Thickness(0, Math.Max(0, y - 1), 0, 0);
        QueueDropLine.IsVisible = true;
    }
    
    private void HideDropLine()
    {
        QueueDropLine.IsVisible = false;
    }
    
    /// <summary>
    /// Near the top or the bottom edge of the queue the drag scrolls it (a long queue could not be reached otherwise)
    /// </summary>
    private void AutoScroll(DragEventArgs e)
    {
        var y = e.GetPosition(QueueScroll).Y;
        var max = Math.Max(0, QueueScroll.Extent.Height - QueueScroll.Viewport.Height);
        if (y < 24)
        {
            QueueScroll.Offset = new Vector(QueueScroll.Offset.X, Math.Max(0, QueueScroll.Offset.Y - 20));
        }
        else
        {
            if (y > QueueScroll.Bounds.Height - 24)
            {
                QueueScroll.Offset = new Vector(QueueScroll.Offset.X, Math.Min(max, QueueScroll.Offset.Y + 20));
            }
        }
    }
    
    private static ListBoxItem? RowOf(object? source)
    {
        return (source as Visual)?.GetSelfAndVisualAncestors().OfType<ListBoxItem>().FirstOrDefault();
    }
}