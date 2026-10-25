using System;
using System.Collections.Generic;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Messaging;
using MusicWaffle.Core.Audio.Models;
using MusicWaffle.Desktop.Models.Messages;
using MusicWaffle.Desktop.Models.Player;
using MusicWaffle.Desktop.Models.UI;

namespace MusicWaffle.Desktop.ViewModels.Main.Body;

internal partial class ContentTableViewModel : ViewModelBase
{
    public event Action? ColumnsChanged;
    
    public NavigationTarget? Target { get; private set; } = null;
    
    [ObservableProperty] private IReadOnlyList<ColumnItem> _columns = [];
    [ObservableProperty] private IReadOnlyList<object> _rows = [];
    
    public void SetContent(NavigationTarget target, IReadOnlyList<ColumnItem> columns, IReadOnlyList<object> rows)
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
    
    public void Request(object value, QueueAction action)
    {
        var mediaItem = value switch
        {
            Track track when track.Data != null => track.Data,
            IMediaItem item => item,
            _ => null
        };
        
        if (mediaItem != null)
        {
            WeakReferenceMessenger.Default.Send(new Messages.QueueRequest(mediaItem, action));
        }
    }
}