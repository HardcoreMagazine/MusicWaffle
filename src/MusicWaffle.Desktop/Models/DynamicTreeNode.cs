namespace MusicWaffle.Desktop.Models;

internal class DynamicTreeNode
{
    public string FullPath { get; set; }
    public bool IsSelected  { get; set; }

    public DynamicTreeNode(string fullPath, bool selected = false)
    {
        FullPath = fullPath;
        IsSelected = selected;
    }
}