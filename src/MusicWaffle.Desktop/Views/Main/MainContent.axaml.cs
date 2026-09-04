using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.VisualTree;
using MusicWaffle.Desktop.ViewModels;
using MusicWaffle.Desktop.ViewModels.FileManagement;

namespace MusicWaffle.Desktop.Views.Main;

public partial class MainContent : UserControl
{
    private const string DefaultTitle = "MusicWaffle";
    private TreeViewItem? SelectedTreeViewItem;
    
    private Window? ParentWindow => TopLevel.GetTopLevel(this) as Window;
    
    public MainContent()
    {
        InitializeComponent();
    }

    private void TreeViewItemOnClick(object? sender, TappedEventArgs e)
    {
        var item = (e.Source as Visual)?.FindAncestorOfType<TreeViewItem>(includeSelf: true);
        if (item is not null)
        {
            // skip root group items ("All","<Home>",...) (with no ancestor)
            var isRootGroupItem = item.FindAncestorOfType<TreeViewItem>(includeSelf: false) is null;
            if (!isRootGroupItem)
            {
                SelectedTreeViewItem?.Classes.Remove("active-tree-item");
                item.Classes.Add("active-tree-item");

                SelectedTreeViewItem = item;

                // update window title to currently selected node name
                if (item.Header is Grid grid) // plain TreeViewItem
                {
                    var textBlock = grid.Children.OfType<TextBlock>().FirstOrDefault();
                    if (textBlock != null)
                    {
                        ParentWindow?.Title = $"{DefaultTitle} - {textBlock.Text}";
                    }
                }
                else // TreeViewItem from nav tree
                {
                    if (item.Header is FileNodeViewModel node)
                    {
                        ParentWindow?.Title = $"{DefaultTitle} - {node.Name}";
                    }
                    else
                    {
                        // neither
                        ParentWindow?.Title = DefaultTitle;
                    }
                }
            }
        }
    }

    private void MainTableOnDoubleClick(object? sender, TappedEventArgs e)
    {
        // on table row double click:
        var row = (e.Source as Visual)?.FindAncestorOfType<TreeDataGridRow>(includeSelf: true);
        if (row?.DataContext is Models.Track item && DataContext is MainViewModel vm)
        {
            // call method inside ViewModel:
            vm.MainTableRowOnDoubleClick(item);
        }
    }
    
    private void QueueItemOnDoubleClick(object? sender, TappedEventArgs e)
    {
        var container = (e.Source as Visual)?.FindAncestorOfType<Grid>(includeSelf: true);
        if (container?.DataContext is Models.Track track && DataContext is MainViewModel vm)
        {
            vm.QueueItemOnDoubleClick(track);
        }
    }
}