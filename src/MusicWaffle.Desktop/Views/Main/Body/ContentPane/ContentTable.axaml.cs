using System;
using System.Collections.Generic;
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
using MusicWaffle.Core.Audio.Models.Playback;
using MusicWaffle.Core.Database.Models;
using MusicWaffle.Core.Diagnostics;
using MusicWaffle.Desktop.Models.Files;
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
    private readonly DropFrame _dropFrame;
    private ContentTableViewModel? _vm;
    private TrackPropertyEditor? _trackPropertyEditor;
    private RadioStationPropertyEditor? _radioStationPropertyEditor;
    private PlaylistPropertyEditor? _playlistPropertyEditor;
    
    public ContentTable()
    {
        InitializeComponent();
        _dropFrame = new DropFrame(MainTable);
        MainTable.AddHandler(ContextRequestedEvent, TableOnContextRequested, RoutingStrategies.Tunnel);
        MainTable.RowDropHandler = new RejectRowDropHandler();
        // moving from a cell to the next one is a leave + an enter (not an over), so both show the frame
        MainTable.AddHandler(DragDrop.DragEnterEvent, MainTableOnDragOver);
        MainTable.AddHandler(DragDrop.DragOverEvent, MainTableOnDragOver);
        MainTable.AddHandler(DragDrop.DragLeaveEvent, MainTableOnDragLeave);
        MainTable.AddHandler(DragDrop.DropEvent, MainTableOnDrop);
    }
    
    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        
        _vm?.ColumnsChanged -= UpdateColumns;
        _vm?.SelectionRequested -= SelectRow;
        _vm?.ActiveItemChanged -= UpdateActiveRows;
        _vm?.AvailabilityChanged -= UpdateInaccessibleRows;
        _vm?.ScreenOrder = null;
        
        _vm = DataContext as ContentTableViewModel;
        
        _vm?.ColumnsChanged += UpdateColumns;
        _vm?.SelectionRequested += SelectRow;
        _vm?.ActiveItemChanged += UpdateActiveRows;
        _vm?.AvailabilityChanged += UpdateInaccessibleRows;
        _vm?.ScreenOrder = GetScreenOrder;
    }
    
    private async void TableMenuItemOnClick(object? sender, RoutedEventArgs e)
    {
        if (_vm != null && sender is MenuItem { Tag: TableAction action, DataContext: IMediaItem value })
        {
            // the whole selection when the row of the menu belongs to it
            var targets = GetTargets(value);
            
            if (action == TableAction.DeleteItem)
            {
                // not a queue request: confirm first, the queue hears about it through 'ItemDeleted'
                await DeleteItemsAsync(targets, false);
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
                    if (value is Track && targets.Count > 1)
                    {
                        // one request for the whole selection: the queue puts the rows in as one block
                        _vm.RequestTableToQueueBatch(targets.OfType<Track>().Cast<IMediaItem>().ToList(), value,
                            action);
                    }
                    else
                    {
                        _vm.RequestTableToQueueAction(value, action);
                    }
                }
            }
        }
    }
    
    private async void CustomizeColumnsMenuItemOnClick(object? sender, RoutedEventArgs e)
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
    
    private async void MainTableOnDoubleClick(object? sender, TappedEventArgs e)
    {
        if (_vm != null 
            && MainTable.CollectionView is { } view
            && (e.Source as Visual)?.FindAncestorOfType<DataGridRow>(includeSelf: true) is { DataContext: IMediaItem clicked } row)
        {
            var restored = clicked switch
            {
                Track { Inaccessible: true } track => track.TryRestore(),
                Playlist playlist when _vm.IsUnreachable(playlist) => _vm.TryRestore(playlist),
                _ => false
            };
            if (restored)
            {
                // its drive is back since the row was loaded
                UpdateInaccessibleRow(row);
            }
            
            switch (clicked)
            {
                case Track { Inaccessible: true } missing:
                    // nothing is played or queued: the user decides what happens to the row
                    await ResolveMissingAsync(missing);
                    break;
                case Playlist unreachable when _vm.IsUnreachable(unreachable):
                    // none of its files is there: a notice only, nothing is played
                    await new Notice("Dialog_FileMissing", "Message_PlaylistFilesMissing").ShowDialog(Root);
                    break;
                case Playlist playlist:
                    // a playlist is not a queue item: its tracks are
                    await _vm.PlayPlaylistAsync(playlist);
                    break;
                default:
                    // the queue gets the order seen on screen (sorted), not the order of the source rows
                    _vm.RequestRebuild(view.OfType<IMediaItem>().ToList(), clicked);
                    break;
            }
        }
    }
    
    private void MainTableOnRowDragStarting(object? sender, DataGridRowDragStartingEventArgs e)
    {
        // only tracks are dragged out of the table (stations and playlists stay where they are), in the order of the table
        var dragged = new HashSet<object>(e.Items, ReferenceEqualityComparer.Instance);
        var tracks = (MainTable.CollectionView is { } view
            ? view.OfType<Track>().Where(x => dragged.Contains(x))
            : e.Items.OfType<Track>()).ToList();
        if (tracks.Count == 0 || tracks.Count != e.Items.Count || e.Data is not DataTransfer data)
        {
            e.Cancel = true;
        }
        else
        {
            // the payload for the app's own drop targets (the grid's built-in payload is for reordering rows, which is refused)
            data.Add(DataTransferItem.Create(TableDragData.Format, new TableDragData(tracks)));
        }
    }
    
    private void MainTableOnDragOver(object? sender, DragEventArgs e)
    {
        // only the rows of the queue and the files from outside are dealt with here (the grid itself deals with the drags of its own rows)
        if (e.DataTransfer.Contains(QueueDragData.Format))
        {
            e.Handled = true;
            if (FindPlaylistDropRow(e, out _) is { } row)
            {
                e.DragEffects = DragDropEffects.Move;
                _dropFrame.Show(row);
            }
            else
            {
                e.DragEffects = DragDropEffects.None;
                _dropFrame.Hide();
            }
        }
        else
        {
            if (e.DataTransfer.Contains(DataFormat.File))
            {
                e.Handled = true;
                var effect = DroppedFilesService.GetEffect(e.DragEffects);
                if (effect != DragDropEffects.None && TryGetFilesDrop(e, out _, out _))
                {
                    // the whole table is the place the files go into
                    e.DragEffects = effect;
                    _dropFrame.Show(MainTable);
                }
                else
                {
                    e.DragEffects = DragDropEffects.None;
                    _dropFrame.Hide();
                }
            }
        }
    }
    
    private void MainTableOnDragLeave(object? sender, DragEventArgs e)
    {
        // a move to the next cell is a leave + an enter: the enter shows the frame again
        _dropFrame.Hide();
    }
    
    private void MainTableOnDrop(object? sender, DragEventArgs e)
    {
        if (e.DataTransfer.Contains(QueueDragData.Format))
        {
            e.Handled = true;
            _dropFrame.Hide();
            if (_vm != null && FindPlaylistDropRow(e, out var data) is { DataContext: Playlist playlist } && data != null)
            {
                e.DragEffects = DragDropEffects.Move;
                _vm.AppendToPlaylist(playlist, data.Items);
            }
            else
            {
                e.DragEffects = DragDropEffects.None;
            }
        }
        else
        {
            if (e.DataTransfer.Contains(DataFormat.File))
            {
                e.Handled = true;
                _dropFrame.Hide();
                var effect = DroppedFilesService.GetEffect(e.DragEffects);
                if (_vm != null && effect != DragDropEffects.None && TryGetFilesDrop(e, out var files, out var directory))
                {
                    e.DragEffects = effect;
                    
                    // after the drop is over: a dialog must not be opened from inside of it
                    var vm = _vm;
                    Dispatcher.Post(() => _ = MoveDroppedFilesAsync(vm, files, directory));
                }
                else
                {
                    e.DragEffects = DragDropEffects.None;
                }
            }
        }
    }
    
    /// <summary>
    /// The row of a playlist under the pointer when the dragged queue rows can be appended to it: the playlist table
    /// is open, the pointer is over a playlist and at least one of the rows is a track
    /// </summary>
    private DataGridRow? FindPlaylistDropRow(DragEventArgs e, out QueueDragData? data)
    {
        data = null;
        if (_vm?.Target == NavigationTarget.PlaylistExplorer
            && e.DataTransfer.TryGetValue(QueueDragData.Format) is { } dragged
            && dragged.Items.Any(x => x.Item is Track)
            && (e.Source as Visual)?.FindAncestorOfType<DataGridRow>(includeSelf: true) is { DataContext: Playlist } row)
        {
            data = dragged;
            return row;
        }
        return null;
    }
    
    /// <summary>
    /// The files dropped from outside and the folder they go into: the table takes a drop now (see "GetDropFolder"), the files
    /// are of the kind it takes and at least one of them is not in the folder yet
    /// </summary>
    private bool TryGetFilesDrop(DragEventArgs e, out DroppedFiles files, out string directory)
    {
        files = DroppedFiles.None;
        directory = string.Empty;
        if (_vm?.GetDropFolder() is { } folder)
        {
            var dropped = DroppedFilesService.Read(e.DataTransfer);
            if (DroppedFilesService.Accepts(dropped, folder.Kind, folder.Directory))
            {
                files = dropped;
                directory = folder.Directory;
                return true;
            }
        }
        return false;
    }
    
    private async Task MoveDroppedFilesAsync(ContentTableViewModel vm, DroppedFiles files, string directory)
    {
        try
        {
            if (!vm.ConfirmMoveOnDragDrop || await MoveDialogService.ConfirmAsync(Root))
            {
                await vm.MoveFilesAsync(files, directory, name => MoveDialogService.AskAboutTakenNameAsync(Root, name));
            }
        }
        catch (Exception ex)
        {
            Log.Write(LogType.ERROR, $"[ContentTable] Failed to move the dropped files into '{directory}', ex: '{ex.Message}'");
        }
    }
    
    private async void MainTableOnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Delete && GetSelection() is { Count: > 0 } selection)
        {
            // Del moves files to the trash; Shift+Del deletes permanently (also what happens to items that are not files)
            e.Handled = true; // mark the event as handled before the first await: after it the event has already bubbled on
            await DeleteItemsAsync(selection, e.KeyModifiers.HasFlag(KeyModifiers.Shift));
        }
        else
        {
            // Ctrl+A and the other shortcuts are not a letter typed
            var isShortcut = e.KeyModifiers.HasFlag(KeyModifiers.Meta)
                             || (e.KeyModifiers.HasFlag(KeyModifiers.Control) && !e.KeyModifiers.HasFlag(KeyModifiers.Alt));
            if (!isShortcut && _vm is { Target: { } target } && MainTable.CollectionView is { } view)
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
    
    private void MainTableOnLoadingRow(object? sender, DataGridRowEventArgs e)
    {
        // rows are recycled: every load sets the marks, whichever way
        UpdateActiveRow(e.Row);
        UpdateInaccessibleRow(e.Row);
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
            
            // copy the items to edit (each copy re-reads its file, so this runs off the UI thread)
            var copies = await Task.Run(() => originals.Select(x => x.Clone()).ToArray());
            // give the copies to the editor view model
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
                // the window exists: give it the new data and bring it to the front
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
            // the whole selection when this row belongs to it (as in a file manager), else this row only
            var targets = GetTargets(item);
            var multi = targets.Count > 1;
            
            var isTrack = item is Track;
            
            // nothing to play or queue: the file is out of reach
            var isInaccessible = _vm?.IsUnreachable(item) == true;
            var isMusic = _vm?.Target == NavigationTarget.Music;
            
            var editable = item is Track track && IsEditable(track);
            
            // favorites need only the database row, not a readable file
            var hasFavorite = item is Track { Data: not null };
            var isFavorite = item is Track { Data.IsFavorite: true };
            
            // properties are hidden when:
            // - the current location is "NavigationTarget.Music": it may hold too many items, and the editor would lag
            // - the track is inaccessible: it could not be read on load, so it cannot be saved
            var hasProperties = editable && !isMusic;
            
            // converting is offered in the folder (local computer) node only
            var canConvert = editable && _vm?.Target == NavigationTarget.LocalComputer;
            
            // refreshing is offered where the table lists what lies on the disk: a folder and the playlists
            var canRefresh = _vm?.Target is NavigationTarget.LocalComputer or NavigationTarget.PlaylistExplorer;
            
            // mapping the lyrics to timings is a part of the "Edit" submenu, it needs the unsynchronized lyrics the file has
            if (menu.Items.OfType<MenuItem>().FirstOrDefault(x => x.Name == nameof(TableTrackEdit)) is { } editMenu
                && editMenu.Items.OfType<MenuItem>().FirstOrDefault(x => x.Name == nameof(TableTrackMapLyrics)) is { } mapLyricsItem)
            {
                mapLyricsItem.IsVisible = editable && item is Track { Lyrics.HasEmbeddedUnsynced: true };
            }
            
            // items of plugins: the "Auto-Tag" submenu (the tracks that can be edited) and the items at the end of the menu
            var autoTagCount = 0;
            var editableTargets = targets.OfType<Track>().Where(IsEditable).Cast<IMediaItem>().ToList();
            if (editableTargets.Count > 0 && menu.Items.OfType<MenuItem>().FirstOrDefault(x => x.Name == nameof(TableTrackAutoTag)) is { } autoTagMenu)
            {
                autoTagCount = autoTagMenu.ShowPluginItems(MenuSlot.TrackAutoTag, PluginMapper.ToMenuContext(MenuSlot.TrackAutoTag, editableTargets));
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
                menu.ShowPluginItems(itemSlot, PluginMapper.ToMenuContext(itemSlot, targets));
            }
            else
            {
                menu.ClearPluginItems();
            }
            
            // a selection of several rows: only what makes sense for all of them
            foreach (var control in menu.Items.OfType<Control>())
            {
                control.IsVisible = control.Name switch
                {
                    nameof(ItemPlayNow) => (!multi || isTrack) && !isInaccessible,
                    nameof(ItemAddNext) or nameof(ItemAddLast) => isTrack && !isInaccessible,
                    nameof(TableMusicSeparator) => isTrack && isMusic,
                    nameof(TableStationEdit) => item is RadioStation && !multi,
                    nameof(TableStationAdd) => item is RadioStation,
                    nameof(TablePlaylistProperties) or nameof(TablePlaylistShowInFileManager) or nameof(TablePlaylistSeparator) => item is Playlist && !multi,
                    nameof(TableTrackPropertiesSeparator) => isTrack && (!multi || autoTagCount > 0),
                    nameof(TableShowInFileManager) => isTrack && !multi,
                    nameof(TableTrackEdit) => canConvert && !multi,
                    nameof(TableTrackAutoTag) => autoTagCount > 0,
                    nameof(TableTrackEditSeparator) => hasFavorite && !multi,
                    nameof(TableTrackAddFavorite) => hasFavorite && !isFavorite && !multi,
                    nameof(TableTrackRemoveFavorite) => isFavorite && !multi,
                    nameof(TableTrackProperties) => hasProperties && !multi,
                    nameof(TableRefreshSeparator) or nameof(TableRefresh) => canRefresh,
                    _ => true
                };
            }
        }
    }
    
    private void TableRefreshOnClick(object? sender, RoutedEventArgs e)
    {
        WeakReferenceMessenger.Default.Send(new Messages.RefreshRequested());
    }
    
    private async void TableStationAddOnClick(object? sender, RoutedEventArgs e)
    {
        var dialog = new AddRadioStation
        {
            DataContext = new AddRadioStationViewModel()
        };
        await dialog.ShowDialog(Root);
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
    
    private void UpdateActiveRows()
    {
        // the rows on screen only: the others are marked when they load
        foreach (var row in MainTable.GetVisualDescendants().OfType<DataGridRow>())
        {
            UpdateActiveRow(row);
        }
    }
    
    private void UpdateActiveRow(DataGridRow row)
    {
        if (_vm != null && row.DataContext is IMediaItem item && _vm.IsActive(item))
        {
            row.Classes.Add("active-table-row");
        }
        else
        {
            row.Classes.Remove("active-table-row");
        }
    }
    
    private void UpdateInaccessibleRows()
    {
        // the rows on screen only: the others are marked when they load
        foreach (var row in MainTable.GetVisualDescendants().OfType<DataGridRow>())
        {
            UpdateInaccessibleRow(row);
        }
    }
    
    private void UpdateInaccessibleRow(DataGridRow row)
    {
        if (_vm != null && row.DataContext is IMediaItem item && _vm.IsUnreachable(item))
        {
            row.Classes.Add("inaccessible-table-row");
        }
        else
        {
            row.Classes.Remove("inaccessible-table-row");
        }
    }
    
    private async Task ResolveMissingAsync(Track track)
    {
        // "yes" removes the row from the library, anything else keeps it
        var dialog = new Confirm("Dialog_FileMissing", "Message_FileMissing", "Action_RemoveFromLibrary", "Action_Keep");
        if (await dialog.ShowDialog<bool>(Root))
        {
            _vm?.RemoveFromLibrary(track);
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
            // the minimum window height always shows at least N rows: 24 for dense rows, 16 for sparse ones.
            // N/2 rows are kept visible on each side of the item as context, so it is easy to spot
            var visibleRows = _vm?.IsDenseRows == true ? 24 : 16;
            var halfViewport = visibleRows / 2;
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
        MainTable.ContextMenu = _vm?.Target switch
        {
            NavigationTarget.OnlineRadio => Resources["TableEmptyAreaMenu"] as ContextMenu,
            NavigationTarget.LocalComputer or NavigationTarget.PlaylistExplorer => Resources["TableRefreshMenu"] as ContextMenu,
            _ => null
        };
        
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
                IsReadOnly = true,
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
                IsReadOnly = true,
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
    
    private async Task DeleteItemsAsync(IReadOnlyList<IMediaItem> items, bool permanent)
    {
        // stations live in the db only: nothing to put into trash
        permanent = permanent || items.Any(x => x is RadioStation);
        
        var dialog = new Confirm("Dialog_ConfirmAction", permanent ? "Message_DeletePermanently" : "Message_MoveToTrash");
        if (await dialog.ShowDialog<bool>(Root))
        {
            // files and playlists are deleted in one pass (the table is rebuilt once)
            // what the trash could not take stays where it is, the user decides about it at the end
            var keptTracks = new List<Track>();
            var keptPlaylists = new List<Playlist>();
            
            var tracks = items.OfType<Track>().ToList();
            if (tracks.Count > 0 && _vm != null)
            {
                keptTracks.AddRange(await _vm.DeleteFilesAsync(tracks, permanent));
            }
            
            foreach (var station in items.OfType<RadioStation>())
            {
                WeakReferenceMessenger.Default.Send(new Messages.ItemDeleted(station));
                RadioStationManagerService.Delete(station);
            }
            
            var playlists = items.OfType<Playlist>().ToList();
            if (playlists.Count > 0 && _vm != null)
            {
                keptPlaylists.AddRange(await _vm.DeletePlaylistsAsync(playlists, permanent));
            }
            
            if (keptTracks.Count > 0 || keptPlaylists.Count > 0)
            {
                await DeleteUntrashableAsync(keptTracks, keptPlaylists);
            }
        }
    }
    
    /// <summary>
    /// The trash could not take these (a USB stick, for example): the user decides whether they are deleted for good
    /// </summary>
    private async Task DeleteUntrashableAsync(IReadOnlyList<Track> tracks, IReadOnlyList<Playlist> playlists)
    {
        var dialog = new Confirm("Dialog_ConfirmAction", "Message_TrashUnavailable");
        if (await dialog.ShowDialog<bool>(Root) && _vm != null)
        {
            if (tracks.Count > 0)
            {
                await _vm.DeleteFilesAsync(tracks, permanent: true);
            }
            
            if (playlists.Count > 0)
            {
                await _vm.DeletePlaylistsAsync(playlists, permanent: true);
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
                // too short to trim: a notice only
                await new Notice("Action_Trim", "Message_TrackTooShortToTrim").ShowDialog(Root);
            }
        }
    }
    
    private void TableTrackMapLyricsOnClick(object? sender, RoutedEventArgs e)
    {
        if (sender is MenuItem { DataContext: Track { Lyrics.HasEmbeddedUnsynced: true } track } && IsEditable(track))
        {
            new LyricsMapper
            {
                DataContext = new LyricsMapperViewModel(track)
            }.Show(Root);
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
    
    /// <summary>
    /// The selected rows in the order of the table (what is seen on screen, sorted)
    /// </summary>
    private IReadOnlyList<IMediaItem> GetSelection()
    {
        var selected = MainTable.SelectedItems;
        if (selected == null || selected.Count == 0)
        {
            return [];
        }
        if (selected.Count == 1)
        {
            return selected[0] is IMediaItem single ? [single] : [];
        }
        
        var set = new HashSet<object>(selected.Cast<object>(), ReferenceEqualityComparer.Instance);
        return MainTable.CollectionView is { } view
            ? view.OfType<IMediaItem>().Where(x => set.Contains(x)).ToList()
            : selected.OfType<IMediaItem>().ToList();
    }
    
    /// <summary>
    /// What a menu action is about: the selection when the row of the menu belongs to it, else this row only
    /// </summary>
    private IReadOnlyList<IMediaItem> GetTargets(IMediaItem clicked)
    {
        var selection = GetSelection();
        return selection.Count > 1 && selection.Any(x => ReferenceEquals(x, clicked))
            ? selection
            : [clicked];
    }
    
    /// <summary>
    /// All the rows in the order of the table (what is seen on screen, sorted)
    /// </summary>
    private IReadOnlyList<IMediaItem> GetScreenOrder()
    {
        return MainTable.CollectionView?.OfType<IMediaItem>().ToList() ?? [];
    }
    
    private static bool IsEditable(Track track) => track is { Inaccessible: false, Data: not null, Lyrics: not null };
}