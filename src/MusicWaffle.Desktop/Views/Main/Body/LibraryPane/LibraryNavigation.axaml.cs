using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using MusicWaffle.Core.Diagnostics;
using MusicWaffle.Desktop.Models.Files;
using MusicWaffle.Desktop.Models.Player;
using MusicWaffle.Desktop.Models.UI;
using MusicWaffle.Desktop.Services.Files;
using MusicWaffle.Desktop.Services.GUI;
using MusicWaffle.Desktop.ViewModels.Main.Body;
using MusicWaffle.Desktop.ViewModels.Main.FileManagement;

namespace MusicWaffle.Desktop.Views.Main.Body.LibraryPane;

internal partial class LibraryNavigation : UserControl
{
    private Window Root => TopLevel.GetTopLevel(this) as Window;
    private readonly TreeView[] _treeViews;
    private readonly DropFrame _dropFrame;
    private readonly DropFrame _playlistsDropFrame;
    private TreeViewItem? _highlighted;
    
    public LibraryNavigation()
    {
        InitializeComponent();
        _treeViews = [LibraryTree, PlaylistsTree, ServicesTree, ComputerTree];
        _dropFrame = new DropFrame(ComputerTree);
        // moving from a node to the next one is a leave + an enter (not an over), so both show the frame
        ComputerTree.AddHandler(DragDrop.DragEnterEvent, ComputerTreeOnDragOver);
        ComputerTree.AddHandler(DragDrop.DragOverEvent, ComputerTreeOnDragOver);
        ComputerTree.AddHandler(DragDrop.DragLeaveEvent, ComputerTreeOnDragLeave);
        ComputerTree.AddHandler(DragDrop.DropEvent, ComputerTreeOnDrop);
        
        _playlistsDropFrame = new DropFrame(PlaylistsTree);
        PlaylistsTree.AddHandler(DragDrop.DragEnterEvent, PlaylistsTreeOnDragOver);
        PlaylistsTree.AddHandler(DragDrop.DragOverEvent, PlaylistsTreeOnDragOver);
        PlaylistsTree.AddHandler(DragDrop.DragLeaveEvent, PlaylistsTreeOnDragLeave);
        PlaylistsTree.AddHandler(DragDrop.DropEvent, PlaylistsTreeOnDrop);
    }
    
    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        if (DataContext is NavigationViewModel { RestoreTarget: { } target } vm)
        {
            SelectTarget(target);
            vm.RestoreTarget = null; // clear it: the saved target is applied only once
        }
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);

        if (DataContext is NavigationViewModel vm)
        {
            vm.TargetSelectionRequested -= SelectTarget;
            vm.TargetSelectionRequested += SelectTarget;
            vm.Cleared -= ClearHighlight;
            vm.Cleared += ClearHighlight;
        }
    }

    private void TreeViewsOnSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (sender is TreeView tree && e.AddedItems.Count != 0 && e.AddedItems[0] is { } item)
        {
            Dispatcher.Post(() =>
            {
                // root TreeViewItem has no tag and is ignored
                if (item is not TreeViewItem { Tag: null })
                {
                    foreach (var other in _treeViews)
                    {
                        if (other != tree)
                        {
                            other.SelectedItem = null;
                        }
                    }
                    
                    Highlight(tree, item);
                    
                    if (DataContext is NavigationViewModel vm)
                    {
                        switch (item)
                        {
                            case TreeViewItem { Tag: NavigationTarget target } leaf:
                                vm.Navigate(target, GetTitle(leaf));
                                break;
                            case FileNodeViewModel folder:
                                vm.NavigateToFolder(folder);
                                break;
                            default:
                                break;
                        }
                    }
                }
                else
                {
                    tree.SelectedItem = null;
                }
                // only one selected node across all trees
            }, DispatcherPriority.Loaded);
        }
    }
    
    private void SelectTarget(NavigationTarget target)
    {
        foreach (var tree in _treeViews)
        {
            var leaf = tree
                .GetLogicalDescendants()
                .OfType<TreeViewItem>()
                .FirstOrDefault(x => Equals(x.Tag, target));
            if (leaf != null)
            {
                tree.SelectedItem = leaf;
                break;
            }
        }
    }
    
    private void ClearHighlight()
    {
        // the node was dropped from the selection (its drive went away): nothing is the open one
        _highlighted?.Classes.Remove("active-tree-item");
        _highlighted = null;
    }
    
    private void Highlight(TreeView tree, object item)
    {
        var container = item as TreeViewItem 
                        ?? tree
                            .GetVisualDescendants()
                            .OfType<TreeViewItem>()
                            .FirstOrDefault(c => c.DataContext == item);
        if (container != null)
        {
            _highlighted?.Classes.Remove("active-tree-item");
            container.Classes.Add("active-tree-item");
            _highlighted = container;
            container.BringIntoView();
        }
    }
    
    /// <summary>
    /// The folder node under the pointer when the dragged table rows can be moved into it: at least one of the tracks
    /// is not in that folder yet
    /// </summary>
    private static TreeViewItem? FindFolderDropItem(DragEventArgs e, out IReadOnlyList<Track> tracks)
    {
        tracks = [];
        if (e.DataTransfer.TryGetValue(TableDragData.Format) is { } dragged
            && (e.Source as Visual)?.FindAncestorOfType<TreeViewItem>(includeSelf: true) is { DataContext: FileNodeViewModel node } item)
        {
            var movable = dragged.Items
                .OfType<Track>()
                .Where(x => x.Data != null && !FileMover.IsInDirectory(x.Data.Location, node.FullPath))
                .ToList();
            if (movable.Count > 0)
            {
                tracks = movable;
                return item;
            }
        }
        return null;
    }
    
    /// <summary>
    /// The folder node under the pointer when the dropped files (from a file manager) can be moved into it: they are
    /// tracks and at least one of them is not in that folder yet
    /// </summary>
    private static TreeViewItem? FindFolderDropItemForFiles(DragEventArgs e, out DroppedFiles files)
    {
        files = DroppedFiles.None;
        if ((e.Source as Visual)?.FindAncestorOfType<TreeViewItem>(includeSelf: true) is { DataContext: FileNodeViewModel node } item)
        {
            var dropped = DroppedFilesService.Read(e.DataTransfer);
            if (DroppedFilesService.Accepts(dropped, DroppedFileKind.Tracks, node.FullPath))
            {
                files = dropped;
                return item;
            }
        }
        return null;
    }
    
    /// <summary>
    /// The playlist explorer node under the pointer when the dropped files (from a file manager) can be moved into the
    /// playlists folder: they are playlists and at least one of them is not in that folder yet
    /// </summary>
    private TreeViewItem? FindPlaylistsDropItem(DragEventArgs e, out DroppedFiles files)
    {
        files = DroppedFiles.None;
        if (DataContext is NavigationViewModel vm
            && (e.Source as Visual)?.FindAncestorOfType<TreeViewItem>(includeSelf: true) is { Tag: NavigationTarget.PlaylistExplorer } item)
        {
            var dropped = DroppedFilesService.Read(e.DataTransfer);
            if (DroppedFilesService.Accepts(dropped, DroppedFileKind.Playlists, vm.PlaylistsDirectory))
            {
                files = dropped;
                return item;
            }
        }
        return null;
    }
    
    /// <summary>
    /// The part of a node that holds its name (the item itself spans its sub-folders too)
    /// </summary>
    private static Control GetHeader(TreeViewItem item)
    {
        return item.GetVisualDescendants().OfType<Control>().FirstOrDefault(x => x.Name == "PART_Header") ?? item;
    }
    
    private static string? GetTitle(TreeViewItem leaf)
    {
        return (leaf.Header as Control)?.FindDescendantOfType<TextBlock>()?.Text ?? leaf.Header?.ToString();
    }

    private void ComputerTreeOnDragOver(object? sender, DragEventArgs e)
    {
        // only the rows of the table and the files from outside are dealt with here
        if (e.DataTransfer.Contains(TableDragData.Format))
        {
            e.Handled = true;
            if (FindFolderDropItem(e, out _) is { } item)
            {
                e.DragEffects = DragDropEffects.Move;
                _dropFrame.Show(GetHeader(item));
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
                if (effect != DragDropEffects.None && FindFolderDropItemForFiles(e, out _) is { } item)
                {
                    e.DragEffects = effect;
                    _dropFrame.Show(GetHeader(item));
                }
                else
                {
                    e.DragEffects = DragDropEffects.None;
                    _dropFrame.Hide();
                }
            }
        }
    }
    
    private void ComputerTreeOnDragLeave(object? sender, DragEventArgs e)
    {
        // a move to the next node is a leave + an enter: the enter shows the frame again
        _dropFrame.Hide();
    }
    
    private void ComputerTreeOnDrop(object? sender, DragEventArgs e)
    {
        if (e.DataTransfer.Contains(TableDragData.Format))
        {
            e.Handled = true;
            _dropFrame.Hide();
            if (DataContext is NavigationViewModel vm && FindFolderDropItem(e, out var tracks) is { DataContext: FileNodeViewModel node })
            {
                e.DragEffects = DragDropEffects.Move;
                
                // after the drop is over: a dialog must not be opened from inside of it
                var directory = node.FullPath;
                Dispatcher.Post(() => _ = MoveDroppedTracksAsync(vm, tracks, directory));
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
                if (DataContext is NavigationViewModel vm
                    && effect != DragDropEffects.None
                    && FindFolderDropItemForFiles(e, out var files) is { DataContext: FileNodeViewModel node })
                {
                    e.DragEffects = effect;
                    
                    // after the drop is over: a dialog must not be opened from inside of it
                    var directory = node.FullPath;
                    Dispatcher.Post(() => _ = MoveDroppedFilesAsync(vm, files, directory));
                }
                else
                {
                    e.DragEffects = DragDropEffects.None;
                }
            }
        }
    }
    
    private void PlaylistsTreeOnDragOver(object? sender, DragEventArgs e)
    {
        // only the files from outside are dealt with here
        if (e.DataTransfer.Contains(DataFormat.File))
        {
            e.Handled = true;
            var effect = DroppedFilesService.GetEffect(e.DragEffects);
            if (effect != DragDropEffects.None && FindPlaylistsDropItem(e, out _) is { } item)
            {
                e.DragEffects = effect;
                _playlistsDropFrame.Show(GetHeader(item));
            }
            else
            {
                e.DragEffects = DragDropEffects.None;
                _playlistsDropFrame.Hide();
            }
        }
    }
    
    private void PlaylistsTreeOnDragLeave(object? sender, DragEventArgs e)
    {
        // a move to the next node is a leave + an enter: the enter shows the frame again
        _playlistsDropFrame.Hide();
    }
    
    private void PlaylistsTreeOnDrop(object? sender, DragEventArgs e)
    {
        if (e.DataTransfer.Contains(DataFormat.File))
        {
            e.Handled = true;
            _playlistsDropFrame.Hide();
            var effect = DroppedFilesService.GetEffect(e.DragEffects);
            if (DataContext is NavigationViewModel vm
                && effect != DragDropEffects.None
                && FindPlaylistsDropItem(e, out var files) != null)
            {
                e.DragEffects = effect;
                
                // after the drop is over: a dialog must not be opened from inside of it
                var directory = vm.PlaylistsDirectory;
                Dispatcher.Post(() => _ = MoveDroppedFilesAsync(vm, files, directory));
            }
            else
            {
                e.DragEffects = DragDropEffects.None;
            }
        }
    }
    
    private async Task MoveDroppedTracksAsync(NavigationViewModel vm, IReadOnlyList<Track> tracks, string directory)
    {
        try
        {
            if (!vm.ConfirmMoveOnDragDrop || await MoveDialogService.ConfirmAsync(Root))
            {
                await vm.MoveTracksAsync(tracks, directory, name => MoveDialogService.AskAboutTakenNameAsync(Root, name));
            }
        }
        catch (Exception ex)
        {
            Log.Write(LogType.ERROR, $"[LibraryNavigation] Failed to move tracks into '{directory}', ex: '{ex.Message}'");
        }
    }
    
    private async Task MoveDroppedFilesAsync(NavigationViewModel vm, DroppedFiles files, string directory)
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
            Log.Write(LogType.ERROR, $"[LibraryNavigation] Failed to move the dropped files into '{directory}', ex: '{ex.Message}'");
        }
    }
    
    private void ComputerTreeOnKeyDown(object? sender, KeyEventArgs e)
    {
        if (DataContext is NavigationViewModel vm)
        {
            var nodes = vm.Explorer.GetVisibleNodes(vm.Explorer.DirectoryTree).ToList();
            var selectedPath = vm.Explorer.SelectedNode?.FullPath;
            var current = nodes.FindIndex(n => n.FullPath == selectedPath);
            
            var index = TypeAheadService.FindNext(nodes, current, e.KeySymbol, n => n.Name);
            if (index >= 0)
            {
                vm.Explorer.SelectedNode = nodes[index];
                e.Handled = true;
            }
        }
    }
}