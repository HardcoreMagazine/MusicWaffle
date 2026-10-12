using System.Linq;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MusicWaffle.Core.Audio;
using MusicWaffle.Desktop.Models;
using MusicWaffle.Desktop.Models.Player;

namespace MusicWaffle.Desktop.ViewModels.Playback;

internal partial class PlayerViewModel
{
    [ObservableProperty] 
    private bool _shuffleEnabled;
    
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(QueuePlaytimeRemaining))]
    private Repeat _repeatMode;
    
    [ObservableProperty]
    private double _playbackSpeed; // between 0.2d, 3d
    
    [ObservableProperty]
    private bool _muted;
    
    [ObservableProperty]
    private double _volume; // between 0d, 100d
    
    //NOT observable: backend only
    private double _lastVolumeValue; // between 0d, 100d; last 'Volume' value before 'mute=on' event
    
    partial void OnShuffleEnabledChanged(bool value)
    {
        if (Queue.Count > 1 && ActiveTrackIndex >= 0)
        {
            if (_unshuffledQueue.Count != Queue.Count)
            {
                _unshuffledQueue = Queue.ToList();
            }
            
            // save current Active states
            var at = ActiveTrack;
            var atp = ActiveTrackPlaytime;
            
            if (value) // true -> shuffle items 
            {
                var shuffled = Queue
                    .Where(x => x != at)
                    .Shuffle()
                    .ToList();
                
                Queue.Clear(); // call order!
                
                if (at != null) // in theory, this validation is not required
                {
                    // when shuffling -> current active item should always be on top
                    Queue.Add(at);
                }
                
                foreach (var track in shuffled)
                {
                    // then we add the rest, minus current, shuffled
                    Queue.Add(track);
                }
            }
            else // false -> restore order (unshuffle)
            {
                Queue.Clear();
                foreach (var track in _unshuffledQueue)
                {
                    Queue.Add(track);
                }
            }
            
            // restore Active states
            if (at != null)
            {
                var newIndex = Queue.IndexOf(at);
                if (newIndex >= 0)
                {
                    ActiveTrackIndex = newIndex;
                    ActiveTrackPlaytime = atp;
                }
            }
        }
    }
    
    partial void OnMutedChanged(bool value)
    {
        if (value) // muting
        {
            _lastVolumeValue = Volume;
            Volume = 0d;
        }
        else // unmuting
        {
            Volume = _lastVolumeValue;
        }
        
        // notify Core:
        BassAudioPlayer.SetVolume(Volume);
    }
    
    partial void OnVolumeChanged(double value)
    {
        Dispatcher.UIThread.Post(() =>
        {
            if (!Muted)
            {
                Volume = value;
                
                // notify Core:
                BassAudioPlayer.SetVolume(Volume);
            }
            else
            {
                // volume is muted and cannot be changed until 'unmute'
                // force back to zero
                Volume = 0d;
            }
        });
    }

    [RelayCommand]
    private void ToggleRepeatMode()
    {
        // OFF [0] -> ONE [1] -> ALL [2] -> OFF [0] ...
        switch (RepeatMode)
        {
            case Repeat.OFF:
                RepeatMode =  Repeat.ONE;
                break;
            case Repeat.ONE:
                RepeatMode = Repeat.ALL;
                break;
            case Repeat.ALL:
            default:
                RepeatMode = Repeat.OFF;
                break;
        }
    }
}