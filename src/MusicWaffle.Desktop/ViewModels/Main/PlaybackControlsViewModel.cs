using System;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using MusicWaffle.Desktop.Models.Messages;
using MusicWaffle.Desktop.Models.Player;
using MusicWaffle.Desktop.Services.App;
using MusicWaffle.Desktop.ViewModels.Main.Body;
using PlayerService = MusicWaffle.Desktop.Services.Playback.PlayerService;

namespace MusicWaffle.Desktop.ViewModels.Main;

internal partial class PlaybackControlsViewModel : ViewModelBase
{
    public PlayerService Player { get; }
    public QueueViewModel Queue { get; }
    
    /// <summary>
    /// The start of the seek bar: 0 for a file. A station has no duration: its bar is the part of the stream that is held in memory,
    /// counted back from the live edge, so its start is below 0
    /// </summary>
    public double SliderMinimum => Queue.ActiveItemIsStation ? -Math.Max(Player.BufferedSeconds, EmptyBarSeconds) : 0d;
    
    /// <summary>
    /// The end of the seek bar: the duration of the item. For a station it is the live edge: 0
    /// </summary>
    public double SliderMaximum
    {
        get
        {
            var duration = Queue.Active?.Item.Duration ?? EmptyBarSeconds;
            return Queue.ActiveItemIsStation ? 0d : duration;
        }
    }
    
    [ObservableProperty] private double _sliderPosition = 0d; // avoid binding directly to Player.Position
    private const double EmptyBarSeconds = 0.0001d; // never exactly 0: the bar is not empty when nothing plays
    private readonly SettingsService _settingsService;
    private bool _isSeeking = false;
    
    public PlaybackControlsViewModel(PlayerService player, QueueViewModel queue, SettingsService settingsService)
    {
        Player = player;
        Queue = queue;
        _settingsService = settingsService;
        
        Player.PropertyChanged += (_, e) =>
        {
            // the player moved: update the slider unless the user is seeking (holding the slider)
            if (e.PropertyName == nameof(Player.Position) && !_isSeeking)
            {
                SliderPosition = Player.Position;
            }
            if (e.PropertyName == nameof(Player.BufferedSeconds))
            {
                OnPropertyChanged(nameof(SliderMinimum));
            }
        };
        Queue.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(Queue.Active))
            {
                OnPropertyChanged(nameof(SliderMinimum));
                OnPropertyChanged(nameof(SliderMaximum));
            }
        };
    }
    
    public void LocateActiveItem()
    {
        if (Queue.Active?.Item is { } item)
        {
            WeakReferenceMessenger.Default.Send(new Messages.LocateRequest(item));
        }
    }

    public void BeginSeek()
    {
        _isSeeking = true;
    }

    public void EndSeek()
    {
        if (_isSeeking)
        {
            _isSeeking = false;
            Player.Seek(SliderPosition);
            SliderPosition = Player.Position; // refresh the slider right away: the player may have rejected the seek (a live stream, say)
        }
    }
    
    [RelayCommand]
    private void Previous()
    {
        // a station has no start to go back to: the queue takes it to the previous station
        if (!Queue.ActiveItemIsStation
            && (Queue.RepeatMode == Repeat.One 
                || (_settingsService.Live.Player.RestartOnPreviousAfterXSeconds && SliderPosition > 20d)))
        {
            Player.Seek(0d);
        }
        else
        {
            Queue.PreviousItemCommand.Execute(null);
        }
    }
    
    [RelayCommand]
    private void ToggleRepeatMode()
    {
        // OFF -> ONE -> ALL -> OFF ...
        Queue.RepeatMode = Queue.RepeatMode switch
        {
            Repeat.Off => Repeat.One,
            Repeat.One => Repeat.All,
            _ => Repeat.Off
        };
    }
}