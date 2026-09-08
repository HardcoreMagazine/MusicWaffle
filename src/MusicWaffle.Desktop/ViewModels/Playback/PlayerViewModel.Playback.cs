using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MusicWaffle.Desktop.Models;

namespace MusicWaffle.Desktop.ViewModels.Playback;

internal partial class PlayerViewModel
{
    [ObservableProperty]
    private bool _playing = false; // should always be initialized with FALSE

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ActiveTrack))]
    [NotifyPropertyChangedFor(nameof(ActiveTrackFullName))]
    [NotifyPropertyChangedFor(nameof(ActiveTrackFileInfo))]
    [NotifyPropertyChangedFor(nameof(QueuePlaytimeRemaining))]
    private int _activeTrackIndex;
        
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(QueuePlaytimeRemaining))]
    private double _activeTrackPlaytime;
    
    partial void OnActiveTrackIndexChanged(int oldValue, int newValue)
    {
        if (oldValue >= 0 && oldValue < Queue.Count)
        {
            Queue[oldValue].IsActive = false;
        }
        
        if (newValue >= 0 && newValue < Queue.Count)
        {
            Queue[newValue].IsActive = true;
        }
        
        ActiveTrackPlaytime = 0d;
    }

    partial void OnPlayingChanged(bool value)
    {
        //TODO....
    }

    partial void OnActiveTrackPlaytimeChanged(double value)
    {
        //TODO: critical: implement this
        // if current time >= duration:
        // begin
        // stop playback + signal Core
        // <duplicating logic: PlayNextTrack -> MOVE TO PRIVATE METHOD>
        // -- signal core when required by PlayNextTrack logic
        // end
    }

    [RelayCommand]
    private void PlayNextTrack()
    {
        if (Queue.Count > 0 && ActiveTrackIndex >= 0)
        {
            switch (RepeatMode)
            {
                case Repeat.ONE:
                    ActiveTrackPlaytime = 0d;
                    break;
                case Repeat.ALL:
                    if (ActiveTrackIndex < Queue.Count - 1)
                    {
                        // if last element in queue is not reached -> take next item
                        ActiveTrackIndex++;
                    }
                    else
                    {
                        // otherwise -> begin playback from first start
                        ActiveTrackIndex = 0;
                    }
                    break;
                case Repeat.OFF:
                default:
                    if (ActiveTrackIndex < Queue.Count - 1)
                    {
                        // if last element in queue is not reached -> take next item
                        ActiveTrackIndex++;
                    }
                    break;
            }
            //TODO: notify Core, somehow
        }
    }

    [RelayCommand]
    private void PlayPreviousTrack()
    {
        if (Queue.Count > 0 && ActiveTrackIndex >= 0)
        {
            // if playback has begun && 20s has passed -> reset time to 0s instead
            if (ActiveTrackPlaytime > 20d)
            {
                ActiveTrackPlaytime = 0d;
            }
            else
            {
                if (ActiveTrackIndex - 1 >= 0)
                {
                    // if previous item exists -> take previous item
                    ActiveTrackIndex--;
                }
                else
                {
                    if (RepeatMode == Repeat.ALL)
                    {
                        // else if repeat ALL is on -> take last item in the queue
                        ActiveTrackIndex = Queue.Count - 1;
                    }
                }
            }
            //TODO double-check logic here
            //TODO notify Core, somehow...
        }
    }
    
    [RelayCommand]
    private void PlayPause()
    {
        //TODO......
    }
}