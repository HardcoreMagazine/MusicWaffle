using System;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CommunityToolkit.Mvvm.Messaging;
using MusicWaffle.Core.Audio.Models;
using MusicWaffle.Core.Database.Library;
using MusicWaffle.Core.Diagnostics;
using MusicWaffle.Desktop.Models.Messages;
using MusicWaffle.Desktop.Models.Player;
using MusicWaffle.Desktop.Models.UI;
using MusicWaffle.Desktop.Services.Files;
using MusicWaffle.Desktop.Services.GUI;
using MusicWaffle.Desktop.Services.Library;
using MusicWaffle.Desktop.Services.Plugins;
using MusicWaffle.Desktop.ViewModels.Dialog;
using MusicWaffle.Desktop.ViewModels.Main.Body;
using MusicWaffle.Desktop.Views.Dialog;
using MusicWaffle.Plugins.Models;

namespace MusicWaffle.Desktop.Views.Main.Body.ContentPane;

internal partial class ContentTable : UserControl
{
    private Window Root => TopLevel.GetTopLevel(this) as Window;
    private ContentTableViewModel? _vm;
    private TrackPropertyEditor? _trackPropertyEditor;
    private RadioStationPropertyEditor? _radioStationPropertyEditor;
    private PlaylistPropertyEditor? _playlistPropertyEditor;
    
    public ContentTable()
    {
        InitializeComponent();
        MainTable.AddHandler(ContextRequestedEvent, TableOnContextRequested, RoutingStrategies.Tunnel);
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
    
    private async void TableMenuItemOnClick(object? sender, RoutedEventArgs e)
    {
        if (_vm != null && sender is MenuItem { Tag: TableAction action, DataContext: IMediaItem value })
        {
            if (action == TableAction.DeleteItem)
            {
                // not a queue request: confirm first, the queue hears about it through 'ItemDeleted'
                await DeleteItemAsync(value, false);
            }
            else
            {
                if (value is Playlist playlist)
                {
                    // a playlist is not a queue item, its members are
                    await _vm.PlayPlaylistAsync(playlist);
                }
                else
                {
                    _vm.RequestTableToQueueAction(value, action);
                }
            }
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
                if (await ccw.ShowDialog<bool>(Root))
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
    
    private async void MainTableOnDoubleClick(object? sender, TappedEventArgs e)
    {
        if (_vm != null 
            && MainTable.CollectionView is { } view
            && (e.Source as Visual)?.FindAncestorOfType<DataGridRow>(includeSelf: true) is { DataContext: IMediaItem clicked })
        {
            if (clicked is Playlist playlist)
            {
                // a playlist is not a queue item: its tracks are
                await _vm.PlayPlaylistAsync(playlist);
            }
            else
            {
                // the queue gets the order seen on screen (sorted), not the order of the source rows
                _vm.RequestRebuild(view.OfType<IMediaItem>().ToList(), clicked);
            }
        }
    }
    
    private async void MainTableOnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Delete && MainTable.SelectedItem is IMediaItem selected)
        {
            // Del: trash (only files) || Shift+Del: remove permanently (default for non-files)
            e.Handled = true; // set to true BEFORE async operation!
            await DeleteItemAsync(selected, e.KeyModifiers.HasFlag(KeyModifiers.Shift));
        }
        else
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
    
    private async void TableTrackPropertiesOnClick(object? sender, RoutedEventArgs e)
    {
        if (sender is MenuItem { DataContext: Track track } && IsEditable(track) && MainTable.CollectionView is { } view)
        {
            // same order as on screen: "previous | next" follows the table
            var originals = view
                .OfType<Track>()
                .Where(IsEditable)
                .ToArray();
            
            // take snapshot of active items (reads every file: off the UI thread)
            var copies = await Task.Run(() => originals.Select(x => x.Clone()).ToArray());
            // use it in vm
            var teVm = new TrackPropertyEditorViewModel(copies, copies[Array.IndexOf(originals, track)]);
            
            // only 1 property editor window can exist at the time
            if (_trackPropertyEditor == null)
            {
                _trackPropertyEditor = new TrackPropertyEditor
                {
                    DataContext = teVm
                };
                _trackPropertyEditor.Closed += (_, _) => _trackPropertyEditor = null;
                _trackPropertyEditor.Show(Root);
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
            var isTrack = item is Track;
            var isMusic = _vm?.Target == NavigationTarget.Music;
            
            var editable = item is Track track && IsEditable(track);
            
            // favorites need only the database row, not a readable file
            var hasFavorite = item is Track { Data: not null };
            var isFavorite = item is Track { Data.IsFavorite: true };
            
            // properties are hidden when:
            // - current location is "NavigationTarget.Music" -- may contain too many items, disabled to avoid lag
            // - track is inaccessible (was unable to read on load, thus can't update/save/write)
            var hasProperties = editable && !isMusic;
            
            // converting is offered in the folder (local computer) node only
            var canConvert = editable && _vm?.Target == NavigationTarget.LocalComputer;
            
            // items of plugins: the "Auto-tag" submenu (a track that can be edited) and the items at the end of the menu
            var autoTagCount = 0;
            if (editable && menu.Items.OfType<MenuItem>().FirstOrDefault(x => x.Name == nameof(TableTrackAutoTag)) is { } autoTagMenu)
            {
                autoTagCount = autoTagMenu.ShowPluginItems(MenuSlot.TrackAutoTag, PluginMapper.ToMenuContext(MenuSlot.TrackAutoTag, item));
            }
            
            MenuSlot? slot = item switch
            {
                Track => MenuSlot.TrackTable,
                RadioStation => MenuSlot.StationTable,
                Playlist => MenuSlot.PlaylistTable,
                _ => null
            };
            if (slot is { } itemSlot)
            {
                menu.ShowPluginItems(itemSlot, PluginMapper.ToMenuContext(itemSlot, item));
            }
            else
            {
                menu.ClearPluginItems();
            }
            
            foreach (var control in menu.Items.OfType<Control>())
            {
                control.IsVisible = control.Name switch
                {
                    nameof(ItemAddNext) or nameof(ItemAddLast) => isTrack,
                    nameof(TableMusicSeparator) => isTrack && isMusic,
                    nameof(TableStationEdit) or nameof(TableStationAdd) => item is RadioStation,
                    nameof(TablePlaylistProperties) or nameof(TablePlaylistShowInFileManager) or nameof(TablePlaylistSeparator) => item is Playlist,
                    nameof(TableTrackPropertiesSeparator) or nameof(TableShowInFileManager) => isTrack,
                    nameof(TableTrackEdit) => canConvert,
                    nameof(TableTrackAutoTag) => autoTagCount > 0,
                    nameof(TableTrackEditSeparator) => hasFavorite,
                    nameof(TableTrackAddFavorite) => hasFavorite && !isFavorite,
                    nameof(TableTrackRemoveFavorite) => isFavorite,
                    nameof(TableTrackProperties) => hasProperties,
                    _ => true
                };
            }
        }
    }
    
    private async void TableStationAddOnClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            var dialog = new AddRadioStation
            {
                DataContext = new AddRadioStationViewModel()
            };
            await dialog.ShowDialog(Root);
        }
        catch (Exception ex)
        {
            Log.Write(LogType.ERROR, $"[ContentTable] Error creating 'AddRadioStation' window: '{ex.Message}'");
        }
    }
    
    private void TableStationEditOnClick(object? sender, RoutedEventArgs e)
    {
        if (sender is MenuItem { DataContext: RadioStation station })
        {
            var peVm = new RadioStationPropertyEditorViewModel(station);
            // only 1 station editor window can exist at the time
            if (_radioStationPropertyEditor == null)
            {
                _radioStationPropertyEditor = new RadioStationPropertyEditor
                {
                    DataContext = peVm
                };
                _radioStationPropertyEditor.Closed += (_, _) => _radioStationPropertyEditor = null;
                _radioStationPropertyEditor.Show(Root);
            }
            else
            {
                _radioStationPropertyEditor.DataContext = peVm;
                _radioStationPropertyEditor.Activate();
            }
        }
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
                
                // a new column can inherit the previous target's sort (e.g. matching key) -> reset it
                foreach (var column in MainTable.Columns)
                {
                    column.SortDirection = null;
                }
                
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
    
    private void UpdateColumns()
    {
        // ContextMenu for empty table (outside of rows)
        MainTable.ContextMenu = _vm?.Target == NavigationTarget.OnlineRadio 
            ? Resources["TableEmptyAreaMenu"] as ContextMenu 
            : null;
        
        // TEST RADIO: https://25503.live.streamtheworld.com/RADIO_ENERGYAAC_H.aac
        MainTable.Columns.Clear();
        if (_vm is { Target: { } target, ColumnGroup: { } group })
        {
            foreach (var column in group.Displayed)
            {
                var dataGridColumn = CreateColumn(column, target);
                dataGridColumn.PropertyChanged += (_, e) =>
                {
                    // enables width persistence for column widths
                    if (e.Property == DataGridColumn.WidthProperty)
                    {
                        var width = e.GetNewValue<DataGridLength>();
                        column.Width = new DataGridLength(width.Value, width.UnitType);
                    }
                };
                MainTable.Columns.Add(dataGridColumn);
            }
            
            RestoreSort(group);
            WatchSort(group);
        }
    }
    
    private DataGridColumn CreateColumn(ColumnItem column, NavigationTarget target)
    {
        // icons instead of text: the cell template of the column (null = plain text)
        var cell = column.Key switch
        {
            nameof(Track.Data.IsFavorite) => "TableFavoriteCell",
            nameof(Track.Data.TrackRating) => "TableTrackRatingCell",
            nameof(Track.Data.AlbumRating) => "TableAlbumRatingCell",
            _ => null
        };
        if (cell != null)
        {
            return new DataGridTemplateColumn
            {
                Header = column.Header,
                ColumnKey = column.Key,
                Width = column.Width,
                CellTemplate = Resources[cell] as IDataTemplate,
                SortMemberPath = $"{nameof(Track.Data)}.{column.Key}",
            };
        }
        else
        {
            return new DataGridTextColumn
            {
                Header = column.Header,
                ColumnKey = column.Key,
                Binding = ColumnBinding.Create(column.Key, target),
                Width = column.Width,
            };
        }
    }
    
    private void ItemFavoriteOnClick(object? sender, TappedEventArgs e)
    {
        if (sender is Control cell && cell.DataContext is Track { Data: { } data } track)
        {
            TrackManagerService.SetFavorite(track, !data.IsFavorite);
            track.RefreshData();
        }
    }
    
    private void TableTrackConvertOnClick(object? sender, RoutedEventArgs e)
    {
        if (sender is MenuItem { DataContext: Track track } && IsEditable(track))
        {
            new TrackFileConverter
            {
                DataContext = new TrackFileConverterViewModel(track)
            }.Show(Root);
        }
    }
    
    private async Task DeleteItemAsync(IMediaItem item, bool permanent)
    {
        //TODO: low: this might need to be changed when new features are added
        
        // stations live in the db only: nothing to put into trash
        permanent = permanent || item is RadioStation;
        
        var dialog = new Confirm("Dialog_ConfirmAction", permanent ? "Message_DeletePermanently" : "Message_MoveToTrash");
        if (await dialog.ShowDialog<bool>(Root))
        {
            switch (item)
            {
                case Track track:
                    _vm?.DeleteFile(track, permanent);
                    break;
                case RadioStation station:
                    WeakReferenceMessenger.Default.Send(new Messages.ItemDeleted(station));
                    RadioStationManagerService.Delete(station);
                    break;
                case Playlist playlist:
                    _vm?.DeletePlaylist(playlist, permanent);
                    break;
                default:
                    break;
            }
        }
    }
    
    private void TablePlaylistPropertiesOnClick(object? sender, RoutedEventArgs e)
    {
        if (sender is MenuItem { DataContext: Playlist playlist })
        {
            var peVm = new PlaylistPropertyEditorViewModel(playlist);
            // only 1 playlist editor window can exist at the time
            if (_playlistPropertyEditor == null)
            {
                _playlistPropertyEditor = new PlaylistPropertyEditor
                {
                    DataContext = peVm
                };
                _playlistPropertyEditor.Closed += (_, _) => _playlistPropertyEditor = null;
                _playlistPropertyEditor.Show(Root);
            }
            else
            {
                _playlistPropertyEditor.DataContext = peVm;
                _playlistPropertyEditor.Activate();
            }
        }
    }
    
    private async void TableShowInFileManagerOnClick(object? sender, RoutedEventArgs e)
    {
        if (sender is MenuItem { DataContext: IMediaItem item })
        {
            await FileManagerService.RevealAsync(item.Location);
        }
    }
    
    private async void TableTrackTrimOnClick(object? sender, RoutedEventArgs e)
    {
        if (sender is MenuItem { DataContext: Track { Data: not null } track } && IsEditable(track))
        {
            if (track.Data.Duration > 1d)
            {
                new TrackTrimmer
                {
                    DataContext = new TrackTrimmerViewModel(track)
                }.Show(Root);
            }
            else
            {
                // too short to trim: either button just closes the dialog
                await new Confirm("Action_Trim", "Message_TrackTooShortToTrim").ShowDialog<bool>(Root);
            }
        }
    }
    
    private void TableTrackAddFavoriteOnClick(object? sender, RoutedEventArgs e)
    {
        ApplyFavorite(sender, true);
    }
    
    private void TableTrackRemoveFavoriteOnClick(object? sender, RoutedEventArgs e)
    {
        ApplyFavorite(sender, false);
    }
    
    private static void ApplyFavorite(object? sender, bool value)
    {
        if (sender is MenuItem { DataContext: Track { Data: not null } track })
        {
            TrackManagerService.SetFavorite(track, value);
            track.RefreshData();
        }
    }
    
    private static bool IsEditable(Track track) => track is { Inaccessible: false, Data: not null, Lyrics: not null };
}