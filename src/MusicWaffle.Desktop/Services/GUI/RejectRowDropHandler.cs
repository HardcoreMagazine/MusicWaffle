using Avalonia.Controls.DataGridDragDrop;

namespace MusicWaffle.Desktop.Services.GUI;

/// <summary>
/// The table never reorders or changes its rows by a drop on itself: every such drop is refused (the rows are dragged to other targets)
/// </summary>
internal sealed class RejectRowDropHandler : IDataGridRowDropHandler
{
    public bool Validate(DataGridRowDropEventArgs args)
    {
        return false;
    }
    
    public bool Execute(DataGridRowDropEventArgs args)
    {
        return false;
    }
}