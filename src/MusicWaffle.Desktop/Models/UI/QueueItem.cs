using CommunityToolkit.Mvvm.ComponentModel;
using MusicWaffle.Core.Audio.Models;

namespace MusicWaffle.Desktop.Models.UI;

internal partial class QueueItem : ObservableObject
{
    public IMediaItem Item { get; private set; }
    
    [ObservableProperty] private bool _isActive = false;
    
    public QueueItem(IMediaItem item)
    {
        Item = item;
    }
}