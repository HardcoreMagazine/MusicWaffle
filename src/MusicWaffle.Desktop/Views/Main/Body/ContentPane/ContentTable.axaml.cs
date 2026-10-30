using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using MusicWaffle.Core.Audio.Models;
using MusicWaffle.Desktop.Models.Messages;
using MusicWaffle.Desktop.Models.UI;
using MusicWaffle.Desktop.Services;
using MusicWaffle.Desktop.ViewModels.Main.Body;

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
        // after layout, so the rows exist and the scroll below has something to work with
        Dispatcher.Post(() => MainTable.SelectedItem = item, DispatcherPriority.Loaded);
    }
    
    private void MainTableOnSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (MainTable.SelectedIndex >= 0 && MainTable.CollectionView is { } view)
        {
            // at least N=24 rows are visible at all times (min window height):
            // keep N/2 rows of context on both sides so the item is easy to spot
            const int visibleRows = 24;
            const int halfViewport = visibleRows / 2;
            
            var items = view.OfType<IMediaItem>().ToList();
            
            MainTable.ScrollIntoView(items[Math.Min(items.Count - 1, MainTable.SelectedIndex + halfViewport)], null);
            MainTable.ScrollIntoView(items[Math.Max(0, MainTable.SelectedIndex - halfViewport)], null);
        }
    }
    
    private void TableMenuItemOnClick(object? sender, RoutedEventArgs e)
    {
        if (_vm != null && sender is MenuItem { Tag: TableToQueueAction action, DataContext: IMediaItem value })
        {
            _vm.RequestAction(value, action);
        }
    }

    private void CustomizeColumnsMenuItemOnClick(object? sender, RoutedEventArgs e)
    {
        //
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
        if (_vm is { Target: { } target })
        {
            foreach (var column in _vm.Columns)
            {
                MainTable.Columns.Add
                (
                    new DataGridTextColumn 
                    {
                        Header = column.Header,
                        ColumnKey = column.Key,
                        Binding = ColumnBinding.Create(column.Key, target),
                        Width = ToDataGridLength(column.Width),
                    }
                );
            }
        }
    }
    
    private static DataGridLength ToDataGridLength(GridLength width) => width.GridUnitType switch
    {
        GridUnitType.Star => new DataGridLength(width.Value, DataGridLengthUnitType.Star),
        GridUnitType.Pixel => new DataGridLength(width.Value, DataGridLengthUnitType.Pixel),
        _ => DataGridLength.Auto
    };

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
                    e.Handled = true;
                }
            }
        }
    }
}