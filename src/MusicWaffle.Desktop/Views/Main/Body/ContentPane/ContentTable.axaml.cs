using System;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using MusicWaffle.Core.Audio.Models;
using MusicWaffle.Desktop.Models.Messages;
using MusicWaffle.Desktop.Models.UI;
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
        _vm = DataContext as ContentTableViewModel;
        _vm?.ColumnsChanged += UpdateColumns;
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
        //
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
}