using CommunityToolkit.Mvvm.ComponentModel;
using MusicWaffle.Core.Audio.Models.Playback;

namespace MusicWaffle.Desktop.Models.UI;

internal partial class QueueItem : ObservableObject
{
    public string Title => Item.Title;
    public string SubTitle => Item.SubTitle;
    public IMediaItem Item { get; private set; }
    
    [ObservableProperty] private bool _isActive = false;
    
    public QueueItem(IMediaItem item)
    {
        Item = item;
    }
    
    public void Refresh()
    {
        // queue binds/displays TITLE + SUBTITLE
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(SubTitle));
    }
}