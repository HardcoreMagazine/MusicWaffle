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
    
    [ObservableProperty] private double _sliderPosition = 0d; // avoid binding directly to Player.Position
    private readonly SettingsService _settingsService;
    private bool _isSeeking = false;
    
    public PlaybackControlsViewModel(PlayerService player, QueueViewModel queue, SettingsService settingsService)
    {
        Player = player;
        Queue = queue;
        _settingsService = settingsService;
        
        Player.PropertyChanged += (_, e) =>
        {
            // update came from player -> if user is NOT seeking (holding slider) - update the slider
            if (e.PropertyName == nameof(Player.Position) && !_isSeeking)
            {
                SliderPosition = Player.Position;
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
            SliderPosition = Player.Position; // update instantly (change could've been rejected, e.g. live stream)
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