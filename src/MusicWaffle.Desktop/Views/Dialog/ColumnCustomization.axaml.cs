using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using MusicWaffle.Desktop.Models.UI;
using MusicWaffle.Desktop.ViewModels.Dialog;

namespace MusicWaffle.Desktop.Views.Dialog;

public partial class ColumnCustomization : Window
{
    private PointerPressedEventArgs? _dragPress;
    private Point _dragOrigin;
    private ColumnItem? _dragItem;
    
    public ColumnCustomization()
    {
        InitializeComponent();
        foreach (var list in new[] { AvailableList, ActiveList })
        {
            list.AddHandler(PointerPressedEvent, ListOnPointerPressed, RoutingStrategies.Tunnel);
            list.AddHandler(PointerMovedEvent, ListOnPointerMoved, RoutingStrategies.Tunnel);
            // moving from a row to the next one is a leave + an enter (not an over), so both show the line
            list.AddHandler(DragDrop.DragEnterEvent, ListOnDragOver);
            list.AddHandler(DragDrop.DragOverEvent, ListOnDragOver);
            list.AddHandler(DragDrop.DragLeaveEvent, ListOnDragLeave);
            list.AddHandler(DragDrop.DropEvent, ListOnDrop);
        }
    }

    private void AvailableListOnDoubleClick(object? sender, TappedEventArgs e)
    {
        if (DataContext is ColumnCustomizationViewModel vm && vm.MoveToActiveCommand.CanExecute(null))
        {
            vm.MoveToActiveCommand.Execute(null);
        }
    }

    private void ActiveListOnDoubleClick(object? sender, TappedEventArgs e)
    {
        if (DataContext is ColumnCustomizationViewModel vm && vm.MoveToAvailableCommand.CanExecute(null))
        {
            vm.MoveToAvailableCommand.Execute(null);
        }
    }

    private void OnApplyClick(object? sender, RoutedEventArgs e)
    {
        Close(true);
    }

    private void OnCancelClick(object? sender, RoutedEventArgs e)
    {
        Close();
    }
    
    private void ListOnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        _dragPress = null;
        if (sender is ListBox list)
        {
            var point = e.GetCurrentPoint(list);
            if (point.Properties.IsLeftButtonPressed 
                && e.KeyModifiers == KeyModifiers.None 
                && RowOf(e.Source) is { DataContext: ColumnItem item })
            {
                _dragItem = item;
                _dragOrigin = point.Position;
                _dragPress = e;
            }
        }
    }
    
    private async void ListOnPointerMoved(object? sender, PointerEventArgs e)
    {
        if (AvailableDropLine.IsVisible || ActiveDropLine.IsVisible)
        {
            // what is left of a drag that ended outside of the lists
            HideDropLines();
        }
        
        if (sender is ListBox list && _dragPress is { } press && _dragItem is { } item)
        {
            var point = e.GetCurrentPoint(list);
            if (!point.Properties.IsLeftButtonPressed)
            {
                _dragPress = null;
            }
            else
            {
                if (Math.Abs(point.Position.X - _dragOrigin.X) > 4 
                    || Math.Abs(point.Position.Y - _dragOrigin.Y) > 4)
                {
                    _dragPress = null;
                    var data = new DataTransfer();
                    data.Add(DataTransferItem.Create(ColumnDragData.Format, new ColumnDragData(item)));
                    await DragDrop.DoDragDropAsync(press, data, DragDropEffects.Move);
                    HideDropLines();
                }
            }
        }
    }
    
    private void ListOnDragOver(object? sender, DragEventArgs e)
    {
        // only the columns of these two lists: anything else is not accepted
        if (sender is ListBox list 
            && DataContext is ColumnCustomizationViewModel vm 
            && e.DataTransfer.TryGetValue(ColumnDragData.Format) is { } drag 
            && vm.CanPlace(drag.Item, IsActiveList(list)) 
            && GetDropPosition(list, e) is { } place)
        {
            e.DragEffects = DragDropEffects.Move;
            ShowDropLine(list, place.Y);
            AutoScroll(list, e);
        }
        else
        {
            e.DragEffects = DragDropEffects.None;
            HideDropLines();
        }
        e.Handled = true;
    }
    
    private void ListOnDragLeave(object? sender, DragEventArgs e)
    {
        // the pointer moving from a row to the next one raises it too: the line goes only when the pointer is out of the list
        if (sender is ListBox list && !new Rect(list.Bounds.Size).Contains(e.GetPosition(list)))
        {
            HideDropLines();
        }
    }
    
    private void ListOnDrop(object? sender, DragEventArgs e)
    {
        HideDropLines();
        e.DragEffects = DragDropEffects.None;
        if (sender is ListBox list 
            && DataContext is ColumnCustomizationViewModel vm 
            && e.DataTransfer.TryGetValue(ColumnDragData.Format) is { } drag 
            && vm.CanPlace(drag.Item, IsActiveList(list)) 
            && GetDropPosition(list, e) is { } place)
        {
            vm.Place(drag.Item, IsActiveList(list), place.Index);
            e.DragEffects = DragDropEffects.Move;
        }
        e.Handled = true;
    }
    
    private bool IsActiveList(ListBox list)
    {
        return ReferenceEquals(list, ActiveList);
    }
    
    /// <summary>
    /// Where a drop at the pointer inserts: the index in the list (in front of the row under the upper half of the pointer, behind the row
    /// under the lower half, at the end when the pointer is in the empty space under the last row) and the place of the line, from the top of the list.
    /// Null when the pointer is not at a place a drop can go to
    /// </summary>
    private DropPosition? GetDropPosition(ListBox list, DragEventArgs e)
    {
        if (DataContext is ColumnCustomizationViewModel vm)
        {
            var columns = IsActiveList(list) ? vm.ActiveColumns : vm.AvailableColumns;
            if (columns.Count == 0)
            {
                // an empty list takes the drop anywhere
                return new DropPosition(0, 0);
            }
            
            if (RowOf(e.Source) is { DataContext: ColumnItem row } container)
            {
                var index = columns.IndexOf(row);
                if (index >= 0)
                {
                    var after = e.GetPosition(container).Y >= container.Bounds.Height / 2;
                    var y = container.TranslatePoint(new Point(0, after ? container.Bounds.Height : 0), list)?.Y ?? 0;
                    return new DropPosition(after ? index + 1 : index, y);
                }
            }
            
            var last = list.ContainerFromIndex(columns.Count - 1);
            if (last?.TranslatePoint(new Point(0, last.Bounds.Height), list) is { } bottom && e.GetPosition(list).Y >= bottom.Y)
            {
                return new DropPosition(columns.Count, bottom.Y);
            }
        }
        return null;
    }
    
    private void ShowDropLine(ListBox list, double y)
    {
        // one line at a time: the one of the list under the pointer
        HideDropLines();
        var line = IsActiveList(list) ? ActiveDropLine : AvailableDropLine;
        line.Margin = new Thickness(0, Math.Max(0, y - 1), 0, 0);
        line.IsVisible = true;
    }
    
    private void HideDropLines()
    {
        AvailableDropLine.IsVisible = false;
        ActiveDropLine.IsVisible = false;
    }
    
    /// <summary>
    /// Near the top or the bottom edge of the list the drag scrolls it (a long list could not be reached otherwise)
    /// </summary>
    private static void AutoScroll(ListBox list, DragEventArgs e)
    {
        if (list.GetVisualDescendants().OfType<ScrollViewer>().FirstOrDefault() is { } scroll)
        {
            var y = e.GetPosition(scroll).Y;
            var max = Math.Max(0, scroll.Extent.Height - scroll.Viewport.Height);
            if (y < 24)
            {
                scroll.Offset = new Vector(scroll.Offset.X, Math.Max(0, scroll.Offset.Y - 20));
            }
            else
            {
                if (y > scroll.Bounds.Height - 24)
                {
                    scroll.Offset = new Vector(scroll.Offset.X, Math.Min(max, scroll.Offset.Y + 20));
                }
            }
        }
    }
    
    private static ListBoxItem? RowOf(object? source)
    {
        return (source as Visual)?.GetSelfAndVisualAncestors().OfType<ListBoxItem>().FirstOrDefault();
    }
}