using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MusicWaffle.Desktop.Models.Player;
using MusicWaffle.Desktop.Services;
using MusicWaffle.Desktop.ViewModels.Main.Body;

namespace MusicWaffle.Desktop.ViewModels.Main;

internal partial class PlaybackControlsViewModel : ViewModelBase
{
    public PlayerService Player { get; }
    public QueueViewModel Queue { get; }

    [ObservableProperty] private double _sliderPosition = 0d;
    
    private bool _isSeeking = false;
    
    public PlaybackControlsViewModel(PlayerService player, QueueViewModel queue)
    {
        Player = player;
        Queue = queue;

        Player.PropertyChanged += (_, e) =>
        {
            // update came from player -> if user is NOT seeking (holding slider) - update the slider
            if (e.PropertyName == nameof(Player.Position) && !_isSeeking)
            {
                SliderPosition = Player.Position;
            }
        };
    }
    
    [RelayCommand]
    private void PlayPause() => Player.TogglePlayPause();
    
    [RelayCommand]
    private void Next() => Queue.NextItemCommand.Execute(null);
    
    [RelayCommand]
    private void ToggleShuffle() => Queue.ShuffleEnabled = !Queue.ShuffleEnabled;
    
    [RelayCommand]
    private void ToggleMute() => Player.Muted = !Player.Muted;
    
    [RelayCommand]
    private void Previous()
    {
        //TODO: low: "the 20s rule" - this should be a setting (on/off, no customization - keep it simple)
        if (Player.Position > 20d || Queue.RepeatMode == Repeat.One)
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