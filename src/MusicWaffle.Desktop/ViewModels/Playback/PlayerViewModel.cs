using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MusicWaffle.Desktop.Models;

namespace MusicWaffle.Desktop.ViewModels.Playback;

/// <summary>
/// Manages active playback and queue
/// </summary>
internal partial class PlayerViewModel : ObservableObject
{
    // THIS SHOULD ONLY BE USED FOR GUI TESTING
    private readonly DispatcherTimer _playbackTimer;
    
    //TODO load mute, shuffle, repeat, activeTrack, activeTrackName, activeTrackFileInfo, queue - from local DB, last session
    [ObservableProperty]
    private bool _isPlaying = false;
    
    [ObservableProperty]
    private bool _isMuted = false;
    
    [ObservableProperty] 
    private bool _isShuffleOn = false;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(QueuePlaytimeRemaining))]
    private RepeatMode _repeatMode = RepeatMode.OFF;
    
    [ObservableProperty]
    private double _volume = 50d; // between 0d, 100d
    
    private double _lastVolumeValue = 50d; // between 0d, 100d; last 'Volume' value before 'mute=on' event
    
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ActiveTrack))]
    [NotifyPropertyChangedFor(nameof(ActiveTrackFullName))]
    [NotifyPropertyChangedFor(nameof(ActiveTrackFileInfo))]
    [NotifyPropertyChangedFor(nameof(QueuePlaytimeRemaining))]
    private int _activeTrackIndex = -1;
        
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(QueuePlaytimeRemaining))]
    private double _activeTrackPlaytime = 0d;
    
    public Track? ActiveTrack
    {
        get
        {
            return ActiveTrackIndex >= 0 && ActiveTrackIndex < Queue.Count
                ? Queue[ActiveTrackIndex]
                : null;
        }
    }

    public string ActiveTrackFullName
    {
        get
        {
            if (ActiveTrack != null)
            {
                if (!string.IsNullOrWhiteSpace(ActiveTrack.Artist) && !string.IsNullOrWhiteSpace(ActiveTrack.Title))
                {
                    // if Artist && Title are present - use them
                    return $"{ActiveTrack.Artist} - {ActiveTrack.Title}";
                }
                else
                {
                    // otherwise use filename without extension as a name 
                    return ActiveTrack.Filename.Split(".").First();
                }
            }
            else
            {
                return string.Empty;
            }
        }
    }

    public string ActiveTrackFileInfo
    {
        get
        {
            if (ActiveTrack != null)
            {
                return $"{ActiveTrack.Codec}, " +
                       $"{ActiveTrack.SampleRate}, " +
                       $"{ActiveTrack.BitrateMode}, " +
                       $"{ActiveTrack.ChannelMode}, " +
                       $"{Services.TimeConverterService.DoubleToTimeString(ActiveTrack.Duration)}";
            }
            else
            {
                return string.Empty;
            }
        }
    }
    
    public string QueuePlaytimeRemaining
    {
        get
        {
            if (RepeatMode == RepeatMode.ONE 
                || RepeatMode == RepeatMode.ALL 
                || ActiveTrackIndex < 0 
                || ActiveTrack == null 
                || Queue.Count == 0)
            {
                return "--:--:--";
            }
            else
            {
                var remaining = System.Math.Max(0d, ActiveTrack.Duration - ActiveTrackPlaytime);
                // floor value to "0" to avoid floating point errors

                for (var i = ActiveTrackIndex + 1; i < Queue.Count; i++)
                {
                    remaining += Queue[i].Duration;
                }

                return Services.TimeConverterService.DoubleToTimeString(remaining);
            }
        }
    }
    
    public ObservableCollection<Track> Queue { get; } = new();

    private List<Track> _unshuffledQueue = new();

    public PlayerViewModel()
    {
        Queue.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(QueuePlaytimeRemaining));
        };

        _playbackTimer = new DispatcherTimer()
        {
            Interval = TimeSpan.FromMilliseconds(250)
        };
        _playbackTimer.Tick += OnPlaybackTimerTick;
    }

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

    partial void OnIsShuffleOnChanged(bool value)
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
                var shuffled = Queue.Where(x => x != at).Shuffle().ToList();
                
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
                var newIdx = Queue.IndexOf(at);
                if (newIdx >= 0)
                {
                    ActiveTrackIndex = newIdx;
                    ActiveTrackPlaytime = atp;
                }
            }
        }
    }
    
    partial void OnIsMutedChanged(bool value)
    {
        //TODO maybe add 0-value checks and a fallback?
        if (value) // muted
        {
            _lastVolumeValue = Volume;
            Volume = 0d;
            //TODO notify Core, set 'volume' = 0d
        }
        else // unmuted
        {
            Volume = _lastVolumeValue;
            //TODO notify Core, set 'volume' = LastVolumeValue
        }
    }
    
    partial void OnVolumeChanged(double value)
    {
        Dispatcher.UIThread.Post(() => 
        {
            if (!IsMuted)
            {
                Volume = value;
                //TODO notify Core, set 'volume' = value
            }
            else
            {
                // volume is muted and cannot be changed until 'unmute'
                Volume = 0d;
            }
        });
    }
    
    public void SetActiveTrack(Track track)
    {
        //TODO: upon casting this spell, the GUI should auto-scroll to target item.
        
        var idx = Queue.IndexOf(track);
        if (idx >= 0)
        {
            ActiveTrackIndex = idx;
        }
        //else -> method call is out of order, check fire.
    }
    
    /// <summary>
    /// Cleans and rebuilds the queue using provided tracks collection.
    /// </summary>
    /// <param name="tracks">Selected Album/Playlist</param>
    /// <param name="first">First element inside Album/Playlist, the one user double-clicked on</param>
    public void BuildQueue(IEnumerable<Track> tracks, Track first)
    {
        tracks = tracks.ToList(); // flatten to avoid multiple numerations
        foreach (var track in tracks)
        {
            track.IsActive = false; // upon switching sorting and rebuilding the queue - selector breaks, unless values are fixed
        }
        
        _unshuffledQueue.Clear();
        _unshuffledQueue.AddRange(tracks);

        Queue.Clear();
        if (IsShuffleOn)
        {
            // when rebuilding fresh, the item user double-clicked on should always stay on top
            Queue.Add(first);
            // then the rest, shuffled
            foreach (var track in tracks.Where(x => x != first).Shuffle())
            {
                Queue.Add(track);
            }
        }
        else
        {
            // otherwise use the order initially provided from the table
            foreach (var track in tracks)
            {
                Queue.Add(track);
            }
        }
        
        //TODO: order by current table ordering column & direction
        // probably best implemented in MainViewModel (the orchestrator model)
        // since it has near-direct access to MainTable
    }

    // public void AddTrack(Track track) //TODO right-click menu on table: btn 'add track'
    // {
    //     Queue.Add(track);
    //     _unshuffledQueue.Add(track);
    // }
    //TODO: add next (insert as next after current)
    //TODO: add *this* album/playlist to queue
    //TODO: add *this* album/playlist to current - AS NEXT (after current)
    
    [RelayCommand]
    public void PlayNextTrack()
    {
        if (Queue.Count > 0 && ActiveTrackIndex >= 0)
        {
            switch (RepeatMode)
            {
                case RepeatMode.ONE:
                    ActiveTrackPlaytime = 0d;
                    break;
                case RepeatMode.ALL:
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
                case RepeatMode.OFF:
                default:
                    if (ActiveTrackIndex < Queue.Count - 1)
                    {
                        // if last element in queue is not reached -> take next item
                        ActiveTrackIndex++;
                    }
                    break;
            }
        }
    }

    [RelayCommand]
    public void PlayPreviousTrack()
    {
        if (Queue.Count > 0 && ActiveTrackIndex >= 0)
        {
            // if playback has begun && 3s has passed -> reset time to 0s instead
            if (ActiveTrackPlaytime > 3d)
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
                    if (RepeatMode == RepeatMode.ALL)
                    {
                        // else if repeat ALL is on -> take last item in the queue
                        ActiveTrackIndex = Queue.Count - 1;
                    }
                    // otherwise do nothing (how did you get here?)
                }
            }
        }
    }

    partial void OnIsPlayingChanged(bool value)
    {
        if (ActiveTrack != null)
        {
            // THIS SHOULD ONLY BE USED FOR GUI TESTING
            if (value)
            {
                _playbackTimer.Start();
            }
            else
            {
                _playbackTimer.Stop();
            }
        }
        else
        {
            Dispatcher.UIThread.Post(() =>
            {
                IsPlaying = false;
            });
            _playbackTimer.Stop(); // THIS SHOULD ONLY BE USED FOR GUI TESTING
        }
    }
    
    /// THIS SHOULD ONLY BE USED FOR GUI TESTING
    private void OnPlaybackTimerTick(object? sender, EventArgs e)
    {
        if (ActiveTrack != null && IsPlaying)
        {
            ActiveTrackPlaytime += 0.25d;

            if (ActiveTrackPlaytime >= ActiveTrack.Duration)
            {
                PlayNextTrack();
            }
        }
        else
        {
            _playbackTimer.Stop();
        }
    }
    
    /*[RelayCommand]
    public void TogglePlayPause()
    {
        // when ActiveTrack is not set - (? how ?) - play last queue item instead
        if (ActiveTrackIndex < 0 && Queue.Count > 0)
        {
            ActiveTrackIndex = Queue.IndexOf(Queue.Last());
        }

        if (ActiveTrack != null)
        {
            IsPlaying = !IsPlaying;
        }
    }*/
}