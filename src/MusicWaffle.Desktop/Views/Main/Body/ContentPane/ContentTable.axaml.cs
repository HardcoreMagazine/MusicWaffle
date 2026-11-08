using System;
using System.ComponentModel;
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
using MusicWaffle.Desktop.Models.Player;
using MusicWaffle.Desktop.Models.UI;
using MusicWaffle.Desktop.Services;
using MusicWaffle.Desktop.ViewModels.Dialog;
using MusicWaffle.Desktop.ViewModels.Main.Body;
using MusicWaffle.Desktop.Views.Dialog;

namespace MusicWaffle.Desktop.Views.Main.Body.ContentPane;

internal partial class ContentTable : UserControl
{
    private ContentTableViewModel? _vm;
    private TrackPropertyEditor? _trackPropertyEditor;
    private Window ParentWindow => TopLevel.GetTopLevel(this) as Window;
    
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
        
        MainTable.AddHandler(ContextRequestedEvent, TableOnContextRequested, RoutingStrategies.Tunnel);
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
    
    private void RestoreSort(ColumnGroup group)
    {
        if (group.SortColumnIndex < MainTable.Columns.Count)
        {
            // one sorting model serves all targets: swap the previous target's sort for the stored one (single refresh)
            using (MainTable.SortingModel.DeferRefresh())
            {
                MainTable.SortingModel.Clear();
                MainTable.Columns[group.SortColumnIndex].SortDirection = group.SortDirection;
            }
        }
    }

    private void WatchSort(ColumnGroup group)
    {
        // subscribed only after the restore: the grid's own sync during restore must not overwrite the stored sort
        foreach (var column in MainTable.Columns)
        {
            column.PropertyChanged += (_, e) =>
            {
                if (e.Property == DataGridColumn.SortDirectionProperty 
                    && e.GetNewValue<ListSortDirection?>() is { } direction 
                    && column.ColumnKey is string key)
                {
                    group.SortColumnKey = key;
                    group.SortDirection = direction;
                }
            };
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
            if (_vm != null && _vm.ColumnGroup != null)
            {
                var group = _vm.ColumnGroup;
                var ccVm = new ColumnCustomizationViewModel(group.Available, group.Displayed);
                var ccw = new ColumnCustomization
                {
                    DataContext = ccVm
                };
                if (await ccw.ShowDialog<bool>(ParentWindow))
                {
                    group.Displayed = ccVm.ActiveColumns.ToList();
                    group.Available = ccVm.AvailableColumns.Select(x=> new ColumnItem(group.Target, x.Key)).ToList();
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
            && MainTable.CollectionView is { } view
            && (e.Source as Visual)?.FindAncestorOfType<DataGridRow>(includeSelf: true) is { DataContext: IMediaItem clicked })
        {
            // the queue gets the order seen on screen (sorted), not the order of the source rows
            _vm.RequestRebuild(view.OfType<IMediaItem>().ToList(), clicked);
        }
    }
    
    private void UpdateColumns()
    {
        MainTable.Columns.Clear();
        if (_vm is { Target: { } target, ColumnGroup: { } group })
        {
            foreach (var column in group.Displayed)
            {
                var textCol = new DataGridTextColumn
                {
                    Header = column.Header,
                    ColumnKey = column.Key,
                    Binding = ColumnBinding.Create(column.Key, target),
                    Width = column.Width,
                };
                textCol.PropertyChanged += (_, e) =>
                {
                    // enables width persistence for column widths
                    if (e.Property == DataGridColumn.WidthProperty)
                    {
                        var width = e.GetNewValue<DataGridLength>();
                        column.Width = new DataGridLength(width.Value, width.UnitType);
                    }
                };
                MainTable.Columns.Add(textCol);
            }
            
            RestoreSort(group);
            WatchSort(group);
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
    
    private void MainTableOnColumnReordered(object? sender, DataGridColumnEventArgs e)
    {
        if (_vm?.ColumnGroup is { } group)
        {
            // 'Displayed' follows the order on screen
            group.Displayed = MainTable.Columns
                .OrderBy(x => x.DisplayIndex)
                .Select(x => group.Displayed.FirstOrDefault(y => y.Key.Equals(x.ColumnKey)))
                .OfType<ColumnItem>()
                .ToList();
        }
    }
    
    private void TableTrackPropertiesOnClick(object? sender, RoutedEventArgs e)
    {
        if (sender is MenuItem { DataContext: Track track } && IsEditable(track) && MainTable.CollectionView is { } view)
        {
            // same order as on screen: "previous | next" follows the table
            var tracks = view
                .OfType<Track>()
                .Where(IsEditable)
                .ToArray();
            
            var teVm = new TrackPropertyEditorViewModel(tracks, track);
            // only 1 property editor window can exist at the time
            if (_trackPropertyEditor == null)
            {
                _trackPropertyEditor = new TrackPropertyEditor
                {
                    DataContext = teVm
                };
                _trackPropertyEditor.Closed += (_, _) => _trackPropertyEditor = null;
                _trackPropertyEditor.Show(ParentWindow);
            }
            else
            {
                // window exists -> override context, then bring window into view
                _trackPropertyEditor.DataContext = teVm;
                _trackPropertyEditor.Activate();
            }
        }
    }
    
    private void TableOnContextRequested(object? sender, ContextRequestedEventArgs e)
    {
        if ((e.Source as Visual)
            ?.FindAncestorOfType<DataGridRow>(includeSelf: true) is { ContextMenu: { } menu, DataContext: IMediaItem item })
        {
            foreach (var control in menu.Items.OfType<Control>())
            {
                if (control.Name is nameof(TableTrackPropertiesSeparator) or nameof(TableTrackProperties))
                {
                    // these options are not visible/disabled when:
                    // - current location is "NavigationTarget.Music" -- may contain too many items, disabled to avoid system lag
                    // - sender is not row that contains Track object
                    // - sender is Track object, but inaccessible (was unable to read on load, thus can't update/save/write)
                    control.IsVisible = _vm?.Target != NavigationTarget.Music 
                                        && item is Track track 
                                        && IsEditable(track);
                }
            }
        }
    }
    
    private static bool IsEditable(Track track) => track is { Inaccessible: false, Data: not null, Lyrics: not null };
}