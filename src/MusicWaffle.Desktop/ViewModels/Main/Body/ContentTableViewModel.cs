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
    public ColumnGroup? ColumnGroup { get; private set; } = null;
    public bool TargetIsOnlineRadio => Target == NavigationTarget.OnlineRadio;
    
    [ObservableProperty] private IReadOnlyList<IMediaItem> _rows = [];
    private static readonly StringComparison SCM = OperatingSystem.IsLinux() ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
    
    public void RequestRebuild(IReadOnlyList<IMediaItem> ordered, IMediaItem start)
    {
        WeakReferenceMessenger.Default.Send(new Messages.QueueRebuildRequest(ordered, start));
    }
    
    public void RequestTableToQueueAction(IMediaItem value, TableToQueueAction action)
    {
        WeakReferenceMessenger.Default.Send(new Messages.QueueRequest(value, action));
    }
    
    public void SetContent(NavigationTarget target, ColumnGroup? group, IReadOnlyList<IMediaItem> rows)
    {
        var updateRequired = Target != target;
        
        ColumnGroup = group;
        Target = target;
        Rows = rows;
        
        if (updateRequired)
        {
            OnPropertyChanged(nameof(TargetIsOnlineRadio));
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