using System.Linq;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using MusicWaffle.Desktop.Models;
using MusicWaffle.Desktop.Models.UI;
using MusicWaffle.Desktop.ViewModels.Main;
using MusicWaffle.Desktop.ViewModels.Main.FileManagement;
using NavigationViewModel = MusicWaffle.Desktop.ViewModels.Main.Body.NavigationViewModel;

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
        => (leaf.Header as Control)?.FindDescendantOfType<TextBlock>()?.Text ?? leaf.Header?.ToString();
    
    private void ComputerTreeOnKeyDown(object? sender, KeyEventArgs e)
    {
        //TODO
    }
}