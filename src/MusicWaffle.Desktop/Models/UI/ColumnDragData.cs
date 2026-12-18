using Avalonia.Input;

namespace MusicWaffle.Desktop.Models.UI;

/// <summary>
/// What a drag of a column row of the column customization window carries inside the app: the column
/// </summary>
internal sealed class ColumnDragData
{
    public static readonly DataFormat<ColumnDragData> Format = 
        DataFormat.CreateInProcessFormat<ColumnDragData>("MusicWaffle.ColumnDragData");
    
    public ColumnItem Item { get; }
    
    public ColumnDragData(ColumnItem item)
    {
        Item = item;
    }
}