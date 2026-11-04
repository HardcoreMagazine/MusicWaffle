using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using MusicWaffle.Core.Audio.Models;
using MusicWaffle.Core.Diagnostics;
using MusicWaffle.Desktop.Models.Messages;
using MusicWaffle.Desktop.Models.UI;
using MusicWaffle.Desktop.Services;
using MusicWaffle.Desktop.ViewModels.Dialog;
using MusicWaffle.Desktop.ViewModels.Main.Body;
using MusicWaffle.Desktop.Views.Dialog;

namespace MusicWaffle.Desktop.Views.Main.Body.ContentPane;

internal partial class ContentTable : UserControl
{
    private ContentTableViewModel? _vm;
    
    public ContentTable()
    {
        InitializeComponent();
    }
    
    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        
        _vm?.ColumnsChanged -= UpdateColumns;
        _vm?.SelectionRequested -= SelectRow;
        
        _vm = DataContext as ContentTableViewModel;
        
        _vm?.ColumnsChanged += UpdateColumns;
        _vm?.SelectionRequested += SelectRow;
    }
    
    private void SelectRow(IMediaItem item)
    {
        // items must load before selection can be set
        Dispatcher.Post(() =>
        {
            MainTable.SelectedItem = item;
            CenterRow(item);
        }, DispatcherPriority.Loaded);
    }
    
    private void CenterRow(IMediaItem item)
    {
        if (MainTable.CollectionView is { } cv)
        {
            // at least N=24 rows are visible at all times (min window height):
            // keep N/2 rows of context on both sides so the item is easy to spot
            const int visibleRows = 24;
            const int halfViewport = visibleRows / 2;
            var items = cv.OfType<IMediaItem>().ToList();
            var idx = items.IndexOf(item);
            if (idx >= 0)
            {
                MainTable.ScrollIntoView(items[Math.Min(items.Count - 1, idx + halfViewport)], null);
                MainTable.ScrollIntoView(items[Math.Max(0, idx - halfViewport)], null);
            }
        }
    }
    
    private void TableMenuItemOnClick(object? sender, RoutedEventArgs e)
    {
        if (_vm != null && sender is MenuItem { Tag: TableToQueueAction action, DataContext: IMediaItem value })
        {
            _vm.RequestTableToQueueAction(value, action);
        }
    }

    private async void CustomizeColumnsMenuItemOnClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            if (_vm != null && _vm.ColumnGroup != null && TopLevel.GetTopLevel(this) is Window owner)
            {
                var group = _vm.ColumnGroup;
                var ccVm = new ColumnCustomizationViewModel(group.Available, group.Displayed);
                var ccw = new ColumnCustomization
                {
                    DataContext = ccVm
                };
                if (await ccw.ShowDialog<bool>(owner))
                {
                    group.Displayed = ccVm.ActiveColumns.ToList();
                    group.Available = ccVm.AvailableColumns.Select(x=> new ColumnItem(x.Key)).ToList();
                    UpdateColumns();
                }
            }
        }
        catch (Exception ex)
        {
            Log.Write(LogType.ERROR, $"[ContentTable] Error creating 'ColumnCustomization' window: '{ex.Message}'");
        }
    }

    private void MainTableOnDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (_vm != null 
            && (e.Source as Visual)?.FindAncestorOfType<DataGridRow>(includeSelf: true) is { DataContext: IMediaItem clicked })
        {
            _vm.RequestRebuild(clicked);
        }
    }
    
    private void UpdateColumns()
    {
        MainTable.Columns.Clear();
        if (_vm is { Target: { } target, ColumnGroup: { } group })
        {
            foreach (var column in group.Displayed)
            {
                MainTable.Columns.Add
                (
                    new DataGridTextColumn 
                    {
                        Header = column.Header,
                        ColumnKey = column.Key,
                        Binding = ColumnBinding.Create(column.Key, target),
                        Width = column.Width,
                    }
                );
            }
        }
    }
    
    private void MainTableOnKeyDown(object? sender, KeyEventArgs e)
    {
        if (_vm is { Target: { } target } && MainTable.CollectionView is { } view)
        {
            var column = MainTable.Columns.FirstOrDefault(c => c.SortDirection != null) 
                         ?? MainTable.Columns.OrderBy(c => c.DisplayIndex).FirstOrDefault();
            if (column?.ColumnKey is string key)
            {
                var binding = ColumnBinding.Create(key, target);
                var ordered = view.OfType<IMediaItem>().ToList();
                var index = TypeAheadService.FindNext(ordered, MainTable.SelectedIndex, e.KeySymbol, item => ColumnBinding.GetText(item, binding));
                if (index >= 0)
                {
                    MainTable.SelectedIndex = index;
                    MainTable.ScrollIntoView(ordered[index], null);
                    e.Handled = true;
                }
            }
        }
    }
}