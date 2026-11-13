using System;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using MusicWaffle.Desktop.Models.Player;
using MusicWaffle.Desktop.Services;
using MusicWaffle.Desktop.Services.Formatting;
using MusicWaffle.Desktop.ViewModels.Main.Body;
using MusicWaffle.Localization;
using PlayerService = MusicWaffle.Desktop.Services.Playback.PlayerService;

namespace MusicWaffle.Desktop.ViewModels.Main;

internal partial class BottomStatusBarViewModel : ViewModelBase
{
    public string Text => $"{ContentInfo}{QueueInfo}";
    
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Text))]
    private string _contentInfo = string.Empty;
    
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Text))]
    private string _queueInfo = string.Empty;
    
    private readonly ContentTableViewModel _content;
    private readonly QueueViewModel _queue;
    private readonly PlayerService _player;
    
    public BottomStatusBarViewModel(ContentTableViewModel content, QueueViewModel queue, PlayerService player)
    {
        _content = content;
        _queue = queue;
        _player = player;
        
        _content.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(ContentTableViewModel.Rows))
            {
                UpdateContentInfo();
            }
        };
        _queue.Items.CollectionChanged += (_, _) => UpdateQueueInfo();
        _queue.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(QueueViewModel.Active) or nameof(QueueViewModel.RepeatMode))
            {
                UpdateQueueInfo();
            }
        };
        _player.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(PlayerService.Position))
            {
                UpdateQueueInfo();
            }
        };
        
        UpdateContentInfo();
        UpdateQueueInfo();
    }
    
    private void UpdateContentInfo()
    {
        var rows = _content.Rows;
        var tracks = rows.OfType<Track>().ToList();
        if (tracks.Count == rows.Count)
        {
            // if track object -> calculate proper info string
            var filesStr = LocalizationManager.Instance[tracks.Count == 1 ? "Data_File" : "Data_Files"];
            var size =  BytesConverterService.BytesToNamedString(tracks.Sum(x => x.Data?.Size ?? 0L));
            var playtime = TimeConverterService.DoubleToTimeString(tracks.Sum(x => x.Data?.Duration ?? 0d));
            ContentInfo = $"{tracks.Count} {filesStr}, {size}, {playtime}";
        }
        else
        {
            // otherwise -> display item count
            ContentInfo = $"{rows.Count} {LocalizationManager.Instance["Data_Item_s"]}";
        }
    }
    
    private void UpdateQueueInfo()
    {
        // only a 'Track' queue has a "time left" message
        if (_queue.Items.Count > 0 && _queue.Items[0].Item is not Track)
        {
            QueueInfo = string.Empty;
        }
        else
        {
            var remaining = _queue.Active == null || _queue.RepeatMode != Repeat.Off
                ? "--:--"
                : TimeConverterService.DoubleToTimeString(Math.Max(0d, _queue.TailDuration - _player.Position));
            
            QueueInfo = $" / {LocalizationManager.Instance["Data_Queued"]}: {remaining}";
        }
    }
}