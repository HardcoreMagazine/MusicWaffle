using System;
using System.Linq;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using MusicWaffle.Desktop.Models;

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
        // _bassPlayer.Volume = Math.Clamp(Volume / 100d, 0d, 1d);
    }
    
    partial void OnVolumeChanged(double value)
    {
        //TODO: is it safe to notify Core from UI thread???
        Dispatcher.UIThread.Post(() => 
        {
            if (!Muted)
            {
                Volume = value;
                // notify Core:
                // _bassPlayer.Volume = Math.Clamp(Volume / 100d, 0d, 1d);
            }
            else
            {
                // volume is muted and cannot be changed until 'unmute'
                // force back to zero
                Volume = 0d;
            }
        });
    }
}