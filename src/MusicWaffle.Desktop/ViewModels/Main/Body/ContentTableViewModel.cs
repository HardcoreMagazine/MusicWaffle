using System;
using System.Collections.Generic;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Messaging;
using MusicWaffle.Core.Audio.Models;
using MusicWaffle.Desktop.Models.Messages;
using MusicWaffle.Desktop.Models.Player;
using MusicWaffle.Desktop.Models.UI;

namespace MusicWaffle.Desktop.ViewModels.Main.Body;

internal partial class ContentTableViewModel : ViewModelBase
{
    [ObservableProperty] private NavigationTarget? _target;
    [ObservableProperty] private IReadOnlyList<ColumnItem> _columns = ColumnSets.Folder;
    [ObservableProperty] private IReadOnlyList<object> _rows = [];
    [ObservableProperty] private Type _rowType;
    
    public void SetContent(NavigationTarget target, IReadOnlyList<ColumnItem> columns, IReadOnlyList<object> rows)
    {
        Target = target;
        Columns = columns;
        Rows = rows;
        RowType = rows.Count > 0 ? rows[0].GetType() : typeof(object);
    }
    
    public void Request(object value, QueueAction action)
    {
        IMediaItem? mediaItem = value switch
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