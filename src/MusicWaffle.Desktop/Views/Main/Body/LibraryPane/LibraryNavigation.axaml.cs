using System;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using MusicWaffle.Desktop.Models.UI;
using MusicWaffle.Desktop.Services;
using MusicWaffle.Desktop.Services.GUI;
using MusicWaffle.Desktop.ViewModels.Main.Body;
using MusicWaffle.Desktop.ViewModels.Main.FileManagement;

namespace MusicWaffle.Desktop.Views.Main.Body.LibraryPane;

internal partial class LibraryNavigation : UserControl
{
    private readonly TreeView[] _treeViews;
    private TreeViewItem? _highlighted;
    
    public LibraryNavigation()
    {
        InitializeComponent();
        _treeViews = [LibraryTree, PlaylistsTree, ServicesTree, ComputerTree];
    }
    
    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        if (DataContext is NavigationViewModel { RestoreTarget: { } target } vm)
        {
            SelectTarget(target);
            vm.RestoreTarget = null; // reset: already restored
        }
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);

        if (DataContext is NavigationViewModel vm)
        {
            vm.TargetSelectionRequested -= SelectTarget;
            vm.TargetSelectionRequested += SelectTarget;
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
    
    private static string? GetTitle(TreeViewItem leaf)
    {
        return (leaf.Header as Control)?.FindDescendantOfType<TextBlock>()?.Text ?? leaf.Header?.ToString();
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