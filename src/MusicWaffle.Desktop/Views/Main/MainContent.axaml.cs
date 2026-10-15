using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Controls.Selection;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using MusicWaffle.Core.Diagnostics;
using MusicWaffle.Desktop.ViewModels;
using MusicWaffle.Desktop.ViewModels.FileManagement;
using MusicWaffle.Desktop.ViewModels.Popup;
using MusicWaffle.Desktop.Views.Dialog;
using SyncLyricLine = MusicWaffle.Desktop.Models.Player.Lyrics.SyncLyricLine;
using Track = MusicWaffle.Desktop.Models.Player.Track;
using TrackPropertyEditorViewModel = MusicWaffle.Desktop.ViewModels.Popup.TrackPropertyEditorViewModel;

namespace MusicWaffle.Desktop.Views.Main;

public partial class MainContent : UserControl
{
    private Window ParentWindow => TopLevel.GetTopLevel(this) as Window;
    
    private TreeViewItem? SelectedTreeViewItem;
    
    private Window? _trackPropertyEditorWindow;
    
    public MainContent()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        LyricsListBox.AddHandler(PointerPressedEvent, LyricsListBoxOnPointerClick, RoutingStrategies.Tunnel, true);
    }
    
    private void MainTableOnDoubleClick(object? sender, TappedEventArgs e)
    {
        if ((e.Source as Control)?.DataContext is Track track && DataContext is MainViewModel vm)
        {
            vm.TableRowOnDoubleClickCommand.Execute(track);
        }
    }
    
    private void QueueItemOnDoubleClick(object? sender, TappedEventArgs e)
    {
        if ((e.Source as Grid)?.DataContext is Track track && DataContext is MainViewModel vm)
        {
            vm.Player.QueueOnDoubleClickCommand.Execute(track);
        }
    }
    
    private void OnTreeViewSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (sender is TreeView activeTree && e.AddedItems.Count > 0 && e.AddedItems[0] != null)
        {
            var selectedObject = e.AddedItems[0];
            
            Dispatcher.UIThread.Post(() =>
            {
                // get visual TreeViewItem container
                var container = selectedObject switch
                {
                    TreeViewItem tvi => tvi,
                    _ => activeTree.GetVisualDescendants()
                        .OfType<TreeViewItem>()
                        .FirstOrDefault(tvi => tvi.DataContext == selectedObject)
                };
                
                if (container != null)
                {
                    // skip tree roots (with no parent TreeViewItem)
                    var isChildItem = container.FindAncestorOfType<TreeViewItem>(includeSelf: false) != null;
                    if (isChildItem)
                    {
                        // clear selection on all other TreeViews
                        var trees = new[] { LibraryTree, PlaylistsTree, ServicesTree, ComputerTree };
                        foreach (var tree in trees)
                        {
                            if (tree != activeTree)
                            {
                                tree.SelectedItem = null;
                            }
                        }
                        
                        // update styling
                        SelectedTreeViewItem?.Classes.Remove("active-tree-item");
                        container.Classes.Add("active-tree-item");
                        SelectedTreeViewItem = container;
                        
                        // scroll into view 
                        container.BringIntoView();
                        
                        // change title
                        if (DataContext is MainViewModel vm)
                        {
                            var titleText = selectedObject switch
                            {
                                FileNodeViewModel node => node.Name,
                                _ => (container.Header as Control)?.FindDescendantOfType<TextBlock>()?.Text
                                     ?? container.Header?.ToString()
                            };

                            if (!string.IsNullOrEmpty(titleText))
                            {
                                vm.SetMainWindowTitleCommand.Execute(titleText);
                            }
                        }
                    }
                    else
                    {
                        // tree root -> must not be selected
                        activeTree.SelectedItem = null;
                    }
                }
            }, DispatcherPriority.Loaded);
        }
    }
    
    private void NavPanelRightOnSizeChanged(object? sender, SizeChangedEventArgs e)
    {
        var row0 = NavPanelRight.RowDefinitions[0]; // queue
        var row2 = NavPanelRight.RowDefinitions[2]; // tab control
        
        row0.MaxHeight = Math.Max(row0.MinHeight, e.NewSize.Height - NavPanelRightGridSplitter.Bounds.Height - row2.MinHeight);
    }
    
    private async void CustomizeColumnsMenuItemOnClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            if (DataContext is MainViewModel vm)
            {
                var snapshot = vm.AppSettingsService.GetSnapshot();
                
                var ccvm = new ColumnCustomizationViewModel(snapshot.GUI.AvailableColumns, snapshot.GUI.ActiveColumns);
                
                if (await new ColumnCustomization(ccvm).ShowDialog<bool>(ParentWindow))
                {
                    var activeNew = ccvm.GetActive();
                
                    vm.GraphicSettings.ActiveColumns = activeNew;
                    vm.GraphicSettings.AvailableColumns = ccvm.GetAvailable();
                
                    vm.TrackList.MainTableCustomizeColumnsCommand.Execute(activeNew);
                }
            }
        }
        catch (Exception ex)
        {
            Log.Write(LogType.ERROR, $"[Avalonia.MainContent] Exception thrown by 'CustomizeColumnsMenuItemOnClick': '{ex.Message}'");
        }
    }
    
    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        if (DataContext is MainViewModel vm)
        {
            //TODO: low: refactor using WeakReferenceMessenger (how?)
            vm.Player.ActiveLyricChanged -= OnActiveLyricChanged;
            vm.Player.ActiveLyricChanged += OnActiveLyricChanged;
            
            vm.TrackList.MainTableData.RowSelection?.SelectionChanged -= MainTableRowOnSelectionChanged;
            vm.TrackList.MainTableData.RowSelection?.SelectionChanged += MainTableRowOnSelectionChanged;
        }
    }
    
    private void MainTableRowOnSelectionChanged(object? sender, TreeSelectionModelSelectionChangedEventArgs<Track> e)
    {
        if (e.SelectedIndexes.Count > 0)
        {
            var indexPath = e.SelectedIndexes[0];
            
            if (MainTable.Rows != null && MainTable.RowsPresenter != null)
            {
                var rowIndex = MainTable.Rows.ModelIndexToRowIndex(indexPath);
                if (rowIndex >= 0)
                {
                    // at least 26 rows are visible at all times
                    // based off minimum window height
                    const int visibleRows = 26;
                    const int halfViewport = visibleRows / 2;
                    
                    var topIndex = Math.Max(0, rowIndex - halfViewport);
                    var bottomIndex = Math.Min(MainTable.Rows.Count - 1, rowIndex + halfViewport);
                    
                    MainTable.RowsPresenter.BringIntoView(bottomIndex);
                    MainTable.RowsPresenter.BringIntoView(topIndex);
                }
            }
        }
    }
    
    private void OnActiveLyricChanged(SyncLyricLine activeLine)
    {
        var index = LyricsListBox.Items.IndexOf(activeLine);
        if (index >= 0)
        {
            const double lineHeightPx = 23d;
            var containerHeight = LyricsListBox.Bounds.Height;
            
            var visibleLines = containerHeight > 0 
                ? Math.Max(5, (int)(containerHeight / lineHeightPx)) 
                : 5;
            
            var halfViewport = visibleLines / 2;
            
            var topIndex = Math.Max(0, index - halfViewport);
            var bottomIndex = Math.Min(LyricsListBox.Items.Count - 1, index + halfViewport);
            
            var bottomItem = LyricsListBox.Items[bottomIndex];
            var topItem = LyricsListBox.Items[topIndex];
            
            if (bottomItem != null)
            {
                LyricsListBox.ScrollIntoView(bottomItem);
            }
            
            if (topItem != null)
            {
                LyricsListBox.ScrollIntoView(topItem);
            }
        }
    }
    
    private void OnLyricsSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (DataContext is MainViewModel vm && LyricsListBox.SelectedItem is SyncLyricLine line)
        {
            vm.Player.SeekToLyric(line);
            LyricsListBox.SelectedItem = null;
            
            e.Handled = true;
        }
    }
    
    private void LyricsListBoxOnPointerClick(object? sender, PointerPressedEventArgs e)
    {
        // ignore right-click interactions
        // right-click only should trigger ContextMenu, not "seek to lyric" function
        if (e.Properties.IsRightButtonPressed)
        {
            e.Handled = true;
        }
    }
    
    private void TableMenuItemOnClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm && sender is MenuItem menuItem && menuItem.DataContext is Track track)
        {
            switch (menuItem.Name)
            {
                case nameof(TablePlayNow):
                    vm.Player.PlayNowCommand.Execute(track);
                    break;
                case nameof(TableAddNext):
                    vm.Player.AddNextCommand.Execute(track);
                    break;
                case nameof(TableAddLast):
                    vm.Player.AddLastCommand.Execute(track);
                    break;
                case nameof(TableTrackProperties):
                    var currentAlbumData = vm.TrackList.SortedActiveAlbum.ToArray();
                    // only 1 property editor window can exist at the time
                    if (_trackPropertyEditorWindow == null)
                    {
                        _trackPropertyEditorWindow = new TrackPropertyEditor(currentAlbumData, track);
                        _trackPropertyEditorWindow.Closing += (_,_) => _trackPropertyEditorWindow = null;
                        _trackPropertyEditorWindow.Show(ParentWindow);
                    }
                    else
                    {
                        // window exists -> override context
                        _trackPropertyEditorWindow.DataContext = new TrackPropertyEditorViewModel(currentAlbumData, track);
                        // then bring window into view:
                        _trackPropertyEditorWindow.Activate();
                    }
                    break;
                default:
                    break;
            }
        }
    }
    
    private void QueueContextMenuOnOpened(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm && sender is ContextMenu menu && menu.DataContext is Track track)
        {
            if (menu.Items.OfType<MenuItem>().FirstOrDefault(i => i.Name == "QueueItemStopAfter") is MenuItem stopAfterItem)
            {
                // hides option if target is behind current active track
                var targetIdx = vm.Player.Queue.IndexOf(track);
                stopAfterItem.IsVisible = targetIdx >= vm.Player.ActiveTrackIndex;
            }
        }
    }
    
    private void QueueMenuItemOnClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm && sender is MenuItem menuItem && menuItem.DataContext is Track track)
        {
            switch (menuItem.Name)
            {
                // because queue item is a part of DataTemplate we cannot use `nameof(<x:Name_value>)` directly
                case "QueueItemLocateOnDisk":
                    vm.LocateOnLocalDiskCommand.Execute(track);
                    break;
                case "QueueItemPlayNow":
                    vm.Player.QueuePlayNowCommand.Execute(track);
                    break;
                case "QueueItemSkip":
                    vm.Player.QueueSkipItemCommand.Execute(track);
                    break;
                case "QueueItemStopAfter":
                    vm.Player.QueueStopAfterThisTrackCommand.Execute(track);
                    break;
                default:
                    break;
            }
        }
    }
    
    private void LyricGridOnDoubleClick(object? sender, TappedEventArgs e)
    {
        if (DataContext is MainViewModel vm)
        {
            if (!vm.LyricEditMode)
            {
                vm.LyricEditMode = true;
            }
        }
    }
    
    private async void LyricGridMenuItemOnClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm && sender is MenuItem menuItem)
        {
            switch (menuItem.Name)
            {
                case nameof(LyricGridEnableEdit):
                    vm.LyricEditMode = true;
                    break;
                case nameof(LyricsGridSaveChange):
                    await vm.UpdateActiveTrackLyricsCommand.ExecuteAsync(null);
                    vm.LyricEditMode = false;
                    break;
                case nameof(LyricsGridCancelChange):
                    vm.LyricEditMode = false;
                    break;
                default:
                    break;
            }
        }
    }
    
    private void LyricsEditBoxOnLostFocus(object? sender, FocusChangedEventArgs e)
    {
        if (DataContext is MainViewModel vm)
        {
            // ignore context menu & its items
            if (!Equals(e.NewFocusedElement, LyricsEditModeContextMenu) 
                && (e.NewFocusedElement is not MenuItem menuItem || menuItem.Name is not (nameof(LyricsGridSaveChange) or nameof(LyricsGridCancelChange))))
            {
                vm.LyricEditMode = false;
            }
        }
    }
    
    private async void LyricsEditBoxOnKeyDown(object? sender, KeyEventArgs e)
    {
        if (DataContext is MainViewModel vm)
        {
            // Save on CTRL+S press
            if (e.KeyModifiers == KeyModifiers.Control && e.Key == Key.S)
            {
                await vm.UpdateActiveTrackLyricsCommand.ExecuteAsync(null);
                vm.LyricEditMode = false;
                e.Handled = true;
            }
            else
            {
                // Cancel changes on ESC press
                if (e.Key == Key.Escape)
                {
                    vm.LyricEditMode = false;
                    e.Handled = true;
                }
            }
        }
    }
    
    private void ComputerTreeOnKeyDown(object? sender, KeyEventArgs e)
    {
        if (sender is TreeView tv && tv.Name == nameof(ComputerTree) && DataContext is MainViewModel vm)
        {
            var keyChar = !string.IsNullOrEmpty(e.KeySymbol) ? e.KeySymbol[0] : '\0';
            if (!char.IsControl(keyChar) && keyChar != '\0' && vm.TrackList.ActiveAlbum.Count > 0)
            {
                keyChar = char.ToUpperInvariant(keyChar);
                
                var visibleNodes = vm.Explorer.GetVisibleNodes(vm.Explorer.DirectoryTree).ToList();
                if (visibleNodes.Count > 0)
                {
                    var matches = new List<int>();
                    for (var i = 0; i < visibleNodes.Count; i++)
                    {
                        if (Match(visibleNodes[i]))
                        {
                            matches.Add(i);
                        }
                    }
                    
                    if (matches.Count > 0)
                    {
                        var currentIdx = vm.Explorer.SelectedNode != null
                            ? visibleNodes.FindIndex(x => x.FullPath == vm.Explorer.SelectedNode.FullPath)
                            : -1;
                        
                        var matchPos = matches.FindIndex(i => i > currentIdx);
                        
                        var targetIndex = matchPos >= 0 ? matches[matchPos] : matches[0];
                        
                        vm.Explorer.SelectedNode = visibleNodes[targetIndex];
                        tv.Focus();
                        e.Handled = true;
                    }
                }
                
                bool Match(FileNodeViewModel node)
                {
                    var name = node.Name;
                    return !string.IsNullOrEmpty(name) && char.ToUpperInvariant(name[0]) == keyChar;
                }
            }
        }
    }
    
    private void MainTableOnKeyDown(object? sender, KeyEventArgs e)
    {
        if (sender is TreeDataGrid table && DataContext is MainViewModel vm)
        {
            var keyChar = !string.IsNullOrEmpty(e.KeySymbol) ? e.KeySymbol[0] : '\0';
            if (!char.IsControl(keyChar) && keyChar != '\0' && vm.TrackList.ActiveAlbum.Count > 0)
            {
                keyChar = char.ToUpperInvariant(keyChar);
                
                var sortedAlbum = vm.TrackList.SortedActiveAlbum;
                
                // get all matches
                var matches = new List<int>();
                for (var i = 0; i < sortedAlbum.Count; i++)
                {
                    if (Match(sortedAlbum[i]))
                    {
                        matches.Add(i);
                    }
                }
                
                // don't bother if no matches
                if (matches.Count > 0)
                {
                    int relativeIdx;
                    
                    var selectedItem = vm.TrackList.MainTableData.RowSelection?.SelectedItem;
                    // if any item is selected AND selection is relevant
                    if (selectedItem != null && Match(selectedItem))
                    {
                        // user had something selected prior, find selected item index
                        var currentSelectedIdx = vm.TrackList.SortedActiveAlbum
                            .FindIndex(x => x.FullPath == selectedItem.FullPath);
                        // now find index of that index (to calculate next item)
                        var matchPos = matches.IndexOf(currentSelectedIdx);
                        // when current item is last -> take first
                        // else [has item ahead of current] -> take next
                        relativeIdx = matchPos >= 0 && matchPos < matches.Count - 1 
                            ? matches[matchPos + 1] 
                            : matches[0];
                    }
                    else
                    {
                        // nothing selected or selection is irrelevant, pick first match
                        relativeIdx = matches[0];
                    }
                    
                    var targetTrack = vm.TrackList.SortedActiveAlbum[relativeIdx];
                    var targetIdx = vm.TrackList.ActiveAlbum.ToList().FindIndex(x => x.FullPath == targetTrack.FullPath);
                    
                    vm.TrackList.MainTableData.RowSelection?.SelectedIndex = new IndexPath(targetIdx);
                    table.RowsPresenter?.BringIntoView(targetIdx);
                    // table.Focus(); //TODO: low: test both options
                    e.Handled = true;
                }
                
                bool Match(Track value)
                {
                    var match = vm.TrackList.GetValueByCurrentSortingColumn(value);
                    return !string.IsNullOrEmpty(match) && char.ToUpperInvariant(match[0]) == keyChar;
                }
            }
        }
    }
}