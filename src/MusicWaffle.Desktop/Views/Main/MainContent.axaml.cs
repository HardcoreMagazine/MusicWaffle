using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using MusicWaffle.Desktop.ViewModels;
using MusicWaffle.Desktop.ViewModels.FileManagement;

namespace MusicWaffle.Desktop.Views.Main;

public partial class MainContent : UserControl
{
    private TreeViewItem? SelectedTreeViewItem;
    
    public MainContent()
    {
        InitializeComponent();
    }
    
    private void TreeViewItemOnClick(object? sender, TappedEventArgs e)
    {
        var item = (e.Source as Control)?.FindAncestorOfType<TreeViewItem>(includeSelf: true);
        if (item != null)
        {
            // skip root group items ("All","<Home>",...) (with no parent)
            var isChildItem = item.FindAncestorOfType<TreeViewItem>(includeSelf: false) != null;
            if (isChildItem)
            {
                // update selection classes
                SelectedTreeViewItem?.Classes.Remove("active-tree-item");
                item.Classes.Add("active-tree-item");
                
                SelectedTreeViewItem = item;

                // update window title to currently selected node name/header
                if (DataContext is MainViewModel vm)
                {
                    var selectedNode = item.DataContext switch
                    {
                        FileNodeViewModel node => node.Name,
                        _ => (item.Header as Control)?.FindDescendantOfType<TextBlock>()?.Text
                    };

                    vm.SetMainWindowTitleCommand.Execute(selectedNode);
                }
            }
        }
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
            vm.QueueOnDoubleClickCommand.Execute(track);
        }
    }
}