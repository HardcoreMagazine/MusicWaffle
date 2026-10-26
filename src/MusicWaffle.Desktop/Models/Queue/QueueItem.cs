using CommunityToolkit.Mvvm.ComponentModel;
using MusicWaffle.Core.Audio.Models;

namespace MusicWaffle.Desktop.Models.Queue;

internal partial class QueueItem : ObservableObject
{
    public IMediaItem Item { get; private set; }
    
    [ObservableProperty] private bool _isActive;
    
    public QueueItem(IMediaItem item)
    {
        Item = item;
    }
}