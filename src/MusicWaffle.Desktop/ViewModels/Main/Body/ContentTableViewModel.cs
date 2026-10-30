using System;
using System.Collections.Generic;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Messaging;
using MusicWaffle.Core.Audio.Models;
using MusicWaffle.Desktop.Models.Messages;
using MusicWaffle.Desktop.Models.UI;

namespace MusicWaffle.Desktop.ViewModels.Main.Body;

internal partial class ContentTableViewModel : ViewModelBase
{
    public event Action? ColumnsChanged;
    public event Action<IMediaItem>? SelectionRequested;
    public NavigationTarget? Target { get; private set; } = null;
    
    [ObservableProperty] private IReadOnlyList<ColumnItem> _columns = [];
    [ObservableProperty] private IReadOnlyList<IMediaItem> _rows = [];
    private static readonly StringComparison SCM = OperatingSystem.IsLinux() ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
    
    public void RequestRebuild(IMediaItem start)
    {
        WeakReferenceMessenger.Default.Send(new Messages.QueueRebuildRequest(Rows, start));
    }
    
    public void RequestAction(IMediaItem value, TableToQueueAction action)
    {
        WeakReferenceMessenger.Default.Send(new Messages.QueueRequest(value, action));
    }
    
    public void SetContent(NavigationTarget target, IReadOnlyList<ColumnItem> columns, IReadOnlyList<IMediaItem> rows)
    {
        var updateRequired = Target != target || !Columns.SequenceEqual(columns);
        
        Columns = columns;
        Target = target;
        Rows = rows;
        
        if (updateRequired)
        {
            ColumnsChanged?.Invoke();
        }
    }
    
    public void Select(IMediaItem item)
    {
        // rows are re-read on every navigation: match by location, not by instance
        var row = Rows.FirstOrDefault(x => string.Equals(x.Location, item.Location, SCM));
        if (row != null)
        {
            SelectionRequested?.Invoke(row);
        }
    }
}