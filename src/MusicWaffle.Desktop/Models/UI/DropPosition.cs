namespace MusicWaffle.Desktop.Models.UI;

/// <summary>
/// Where a drop inserts: the index in the list, and the place of the line that shows it, from the top of the list
/// </summary>
internal sealed class DropPosition
{
    public int Index { get; }
    public double Y { get; }
    
    public DropPosition(int index, double y)
    {
        Index = index;
        Y = y;
    }
}