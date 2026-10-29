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
    
    public NavigationTarget? Target { get; private set; } = null;
    
    [ObservableProperty] private IReadOnlyList<ColumnItem> _columns = [];
    [ObservableProperty] private IReadOnlyList<IMediaItem> _rows = [];
    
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
    
    public void RequestRebuild(IMediaItem start)
    {
        WeakReferenceMessenger.Default.Send(new Messages.QueueRebuildRequest(Rows, start));
    }
    
    public void RequestAction(IMediaItem value, TableToQueueAction action)
    {
        WeakReferenceMessenger.Default.Send(new Messages.QueueRequest(value, action));
    }
}