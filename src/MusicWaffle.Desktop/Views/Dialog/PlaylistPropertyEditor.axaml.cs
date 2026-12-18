using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.VisualTree;
using MusicWaffle.Core.Audio;
using MusicWaffle.Core.Audio.Models.Playback;
using MusicWaffle.Desktop.Models.UI;
using MusicWaffle.Desktop.ViewModels.Dialog;
using MusicWaffle.Localization;

namespace MusicWaffle.Desktop.Views.Dialog;

public partial class PlaylistPropertyEditor : Window
{
    private PointerPressedEventArgs? _dragPress;
    private Point _dragOrigin;
    private IReadOnlyList<PlaylistEntry> _dragRows = [];
    
    public PlaylistPropertyEditor()
    {
        InitializeComponent();
        EntriesList.AddHandler(PointerPressedEvent, EntriesListOnPointerPressed, RoutingStrategies.Tunnel);
        EntriesList.AddHandler(PointerMovedEvent, EntriesListOnPointerMoved, RoutingStrategies.Tunnel);
        // moving from a row to the next one is a leave + an enter (not an over), so both show the line
        EntriesList.AddHandler(DragDrop.DragEnterEvent, EntriesListOnDragOver);
        EntriesList.AddHandler(DragDrop.DragOverEvent, EntriesListOnDragOver);
        EntriesList.AddHandler(DragDrop.DragLeaveEvent, EntriesListOnDragLeave);
        EntriesList.AddHandler(DragDrop.DropEvent, EntriesListOnDrop);
    }

    private async void AddBtnOnClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is PlaylistPropertyEditorViewModel vm)
        {
            var options = new FilePickerOpenOptions
            {
                Title = LocalizationManager.Instance["Dialog_SelectAudioFile"],
                AllowMultiple = true,
                FileTypeFilter = 
                [
                    new FilePickerFileType(LocalizationManager.Instance["Setting_SupportedFormats"])
                    {
                        Patterns = SupportedFormats.Audio.Select(x => $"*{x}").ToArray()
                    }
                ]
            };
            
            var files = await StorageProvider.OpenFilePickerAsync(options);
            await vm.AddAsync(files.Select(x => x.Path.LocalPath).ToList());
        }
    }
    
    private void RemoveBtnOnClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is PlaylistPropertyEditorViewModel vm && EntriesList.SelectedItems != null)
        {
            vm.Remove(EntriesList.SelectedItems.OfType<PlaylistEntry>().ToList());
        }
    }
    
    private void ApplyBtnOnClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is PlaylistPropertyEditorViewModel vm)
        {
            vm.Apply();
        }
        Close();
    }
    
    private void CancelBtnOnClick(object? sender, RoutedEventArgs e)
    {
        Close();
    }
    
    private void EntriesListOnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        _dragPress = null;
        var point = e.GetCurrentPoint(EntriesList);
        if (point.Properties.IsLeftButtonPressed 
            && e.KeyModifiers == KeyModifiers.None 
            && RowOf(e.Source) is { DataContext: PlaylistEntry entry })
        {
            // the list collapses a selection to the pressed row as the button goes down: the rows to drag are the selection from before
            var selection = GetSelection();
            _dragRows = selection.Count > 1 && selection.Contains(entry)
                ? selection
                : [entry];
            _dragOrigin = point.Position;
            _dragPress = e;
        }
    }
    
    private async void EntriesListOnPointerMoved(object? sender, PointerEventArgs e)
    {
        if (EntriesDropLine.IsVisible)
        {
            // what is left of a drag that ended outside of the list
            HideDropLine();
        }
        
        if (_dragPress is { } press)
        {
            var point = e.GetCurrentPoint(EntriesList);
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
                    var rows = _dragRows;
                    // the press has collapsed the selection: back to the rows that are dragged
                    SelectRows(rows);
                    var data = new DataTransfer();
                    data.Add(DataTransferItem.Create(PlaylistEntryDragData.Format, new PlaylistEntryDragData(rows)));
                    await DragDrop.DoDragDropAsync(press, data, DragDropEffects.Move);
                    HideDropLine();
                }
            }
        }
    }
    
    private void EntriesListOnDragOver(object? sender, DragEventArgs e)
    {
        // only the rows of this list: anything else is not accepted
        if (e.DataTransfer.Contains(PlaylistEntryDragData.Format) && GetDropPosition(e) is { } place)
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
    
    private void EntriesListOnDragLeave(object? sender, DragEventArgs e)
    {
        // the pointer moving from a row to the next one raises it too: the line goes only when the pointer is out of the list
        if (!new Rect(EntriesList.Bounds.Size).Contains(e.GetPosition(EntriesList)))
        {
            HideDropLine();
        }
    }
    
    private void EntriesListOnDrop(object? sender, DragEventArgs e)
    {
        HideDropLine();
        e.DragEffects = DragDropEffects.None;
        if (DataContext is PlaylistPropertyEditorViewModel vm 
            && e.DataTransfer.TryGetValue(PlaylistEntryDragData.Format) is { } drag 
            && GetDropPosition(e) is { } place)
        {
            vm.Move(drag.Items, place.Index);
            SelectRows(drag.Items);
            e.DragEffects = DragDropEffects.Move;
        }
        e.Handled = true;
    }
    
    /// <summary>
    /// The selected rows in the order of the list ("SelectedItems" is in the order of selection)
    /// </summary>
    private IReadOnlyList<PlaylistEntry> GetSelection()
    {
        if (DataContext is PlaylistPropertyEditorViewModel vm && EntriesList.SelectedItems is { Count: > 0 } selected)
        {
            var set = selected.OfType<PlaylistEntry>().ToHashSet();
            return vm.Entries.Where(set.Contains).ToList();
        }
        return [];
    }
    
    private void SelectRows(IReadOnlyList<PlaylistEntry> rows)
    {
        if (EntriesList.SelectedItems is { } selected)
        {
            selected.Clear();
            foreach (var row in rows)
            {
                selected.Add(row);
            }
        }
    }
    
    /// <summary>
    /// Where a drop at the pointer inserts: the index in the list (in front of the row under the upper half of the pointer, behind the row
    /// under the lower half, at the end when the pointer is in the empty space under the last row) and the place of the line, from the top of the list.
    /// Null when the pointer is not at a place a drop can go to
    /// </summary>
    private DropPosition? GetDropPosition(DragEventArgs e)
    {
        if (DataContext is PlaylistPropertyEditorViewModel vm)
        {
            if (RowOf(e.Source) is { DataContext: PlaylistEntry row } container)
            {
                var index = vm.Entries.IndexOf(row);
                if (index >= 0)
                {
                    var after = e.GetPosition(container).Y >= container.Bounds.Height / 2;
                    var y = container.TranslatePoint(new Point(0, after ? container.Bounds.Height : 0), EntriesList)?.Y ?? 0;
                    return new DropPosition(after ? index + 1 : index, y);
                }
            }
            
            var last = vm.Entries.Count > 0 ? EntriesList.ContainerFromIndex(vm.Entries.Count - 1) : null;
            if (last?.TranslatePoint(new Point(0, last.Bounds.Height), EntriesList) is { } bottom && e.GetPosition(EntriesList).Y >= bottom.Y)
            {
                return new DropPosition(vm.Entries.Count, bottom.Y);
            }
        }
        return null;
    }
    
    private void ShowDropLine(double y)
    {
        EntriesDropLine.Margin = new Thickness(0, Math.Max(0, y - 1), 0, 0);
        EntriesDropLine.IsVisible = true;
    }
    
    private void HideDropLine()
    {
        EntriesDropLine.IsVisible = false;
    }
    
    /// <summary>
    /// Near the top or the bottom edge of the list the drag scrolls it (a long list could not be reached otherwise)
    /// </summary>
    private void AutoScroll(DragEventArgs e)
    {
        if (EntriesList.GetVisualDescendants().OfType<ScrollViewer>().FirstOrDefault() is { } scroll)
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