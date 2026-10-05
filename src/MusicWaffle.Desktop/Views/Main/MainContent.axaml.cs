using System;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Controls.Selection;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using MusicWaffle.Core.Diagnostics;
using MusicWaffle.Desktop.Models;
using MusicWaffle.Desktop.ViewModels;
using MusicWaffle.Desktop.ViewModels.FileManagement;
using MusicWaffle.Desktop.ViewModels.Popup;
using MusicWaffle.Desktop.Views.Dialog;

namespace MusicWaffle.Desktop.Views.Main;

public partial class MainContent : UserControl
{
    private Window ParentWindow => TopLevel.GetTopLevel(this) as Window;
    
    private TreeViewItem? SelectedTreeViewItem;
    
    public MainContent()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }
    
    private void MainTableOnDoubleClick(object? sender, TappedEventArgs e)
    {
        if ((e.Source as Control)?.DataContext is Models.Track track && DataContext is MainViewModel vm)
        {
            vm.TableRowOnDoubleClickCommand.Execute(track);
        }
    }
    
    private void QueueItemOnDoubleClick(object? sender, TappedEventArgs e)
    {
        if ((e.Source as Grid)?.DataContext is Models.Track track && DataContext is MainViewModel vm)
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
            vm.Player.ActiveLyricChanged -= OnActiveLyricChanged;
            vm.Player.ActiveLyricChanged += OnActiveLyricChanged;
            
            if (vm.TrackList.MainTableData.RowSelection != null)
            {
                vm.TrackList.MainTableData.RowSelection.SelectionChanged -= MainTableRowOnSelectionChanged;
                vm.TrackList.MainTableData.RowSelection.SelectionChanged += MainTableRowOnSelectionChanged;
            }
        }
    }
    
    private void MainTableRowOnSelectionChanged(object? sender, TreeSelectionModelSelectionChangedEventArgs<Track> e)
    {
        if (e.SelectedIndexes.Count > 0)
        {
            var indexPath = e.SelectedIndexes[0];
            var rowIndex = MainTable.Rows?.ModelIndexToRowIndex(indexPath) ?? -1;
            if (rowIndex >= 0)
            {
                MainTable.RowsPresenter?.BringIntoView(rowIndex);
            }
        }
    }
    
    private void OnActiveLyricChanged(SyncLyricLine activeLine)
    {
        //TODO: med: this is working, but we need to do it better 
        LyricsListBox.ScrollIntoView(activeLine);
    }
    
    private void OnLyricsSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (DataContext is MainViewModel vm && LyricsListBox.SelectedItem is SyncLyricLine line)
        {
            vm.Player.SeekToLyric(line);
            LyricsListBox.SelectedItem = null;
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
}