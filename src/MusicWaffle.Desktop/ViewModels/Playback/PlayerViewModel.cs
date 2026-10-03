using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MusicWaffle.Core.Audio;
using MusicWaffle.Desktop.Models;

namespace MusicWaffle.Desktop.ViewModels.Playback;

/// <summary>
/// Modular playback and queue manager
/// </summary>
internal partial class PlayerViewModel : ObservableObject
{
    //CODE STRUCTURE:
    //PUBLIC PROP
    //PRIVATE PROP
    //CTOR (secondary ctor)
    //PUBLIC METHOD
    //'RelayCommand' METHOD (normally 'private')
    //PRIVATE METHOD
    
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
                return string.Join(", ", 
                    [
                        ActiveTrack.Codec, 
                        ActiveTrack.SampleRate,
                        ActiveTrack.BitrateMode,
                        ActiveTrack.ChannelMode,
                        Services.TimeConverterService.DoubleToTimeString(ActiveTrack.Duration)
                    ]);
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
            if (RepeatMode is Repeat.ONE or Repeat.ALL || ActiveTrack == null || Queue.Count == 0)
            {
                return "--:--:--";
            }
            else
            {
                // floor value to "0" to avoid floating point issues
                var remaining = Math.Max(0d, ActiveTrack.Duration - ActiveTrackPlaytime);
                for (var i = ActiveTrackIndex + 1; i < Queue.Count; i++)
                {
                    remaining += Queue[i].Duration;
                }
                return Services.TimeConverterService.DoubleToTimeString(remaining);
            }
        }
    }

    public ObservableCollection<Track> Queue { get; } = [];
    
    private List<Track> _unshuffledQueue = []; // duplicates raw Queue order
    
    private AppSettings _appSettings;
    
    private BassAudioPlayer _bassPlayer;
    
    private readonly DispatcherTimer _progressTimer; // used to track player progress
    
    private bool _isTimerTick;
    
    private bool _isSeeking = false;
    
    public PlayerViewModel(PlayerSession session, AppSettings appSettings)
    {
        _appSettings = appSettings;
        
        LoadSession(session);
        
        _bassPlayer = new BassAudioPlayer(_appSettings.General.PlaybackDeviceIndex);
        
        _progressTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        
        _progressTimer.Tick += (_, _) =>
        {
            if (Playing && !_isSeeking)
            {
                _isTimerTick = true;
                ActiveTrackPlaytime = _bassPlayer.Position;
                _isTimerTick = false;
            }
        };
        
        Queue.CollectionChanged += (_, _) => { OnPropertyChanged(nameof(QueuePlaytimeRemaining)); };
    }

    public void LoadSession(PlayerSession session)
    {
        Queue.Clear();
        foreach (var track in session.Queue.Select(x => new Track(x)))
        {
            Queue.Add(track);
        }
        
        _unshuffledQueue.Clear();
        _unshuffledQueue.AddRange(session.UnshuffledQueue.Select(x => new Track(x)));
        
        ActiveTrackIndex = session.ActiveTrackIndex;
        if (_appSettings.Player.SaveActiveTrackPlaytime)
        {
            ActiveTrackPlaytime = session.ActiveTrackPlaytime;
        }
        else
        {
            ActiveTrackPlaytime = 0d;
        }
        
        PlaybackSpeed = session.PlaybackSpeed;
        
        ShuffleEnabled = session.ShuffleEnabled;
        RepeatMode = session.RepeatMode;
        Muted = session.Muted;
        
        Volume = session.CurrentVolume;
        _lastVolumeValue = session.LastVolumeValue;
    }

    // it is necessary that this method to be called on shutdown 
    public void DisposeBassPlayer()
    {
        _bassPlayer?.Dispose();
    }
    
    /// <summary>
    /// Activates selected track, if 'track' is a part of Queue
    /// </summary>
    public void SetActiveTrack(Track track)
    {
        if (TrySetActiveTrack(track))
        {
            if (!Playing && _appSettings.Player.BeginPlayOnDoubleClick)
            {
                Playing = true;
            }
        }
    }
    
    /// <summary>
    /// Cleans and rebuilds the queue using provided tracks collection.
    /// </summary>
    /// <param name="tracks">Selected Album/Playlist</param>
    /// <param name="first">First element inside Album/Playlist, the one user double-clicked on</param>
    public void BuildQueue(IEnumerable<Track> tracks, Track first)
    {
        tracks = tracks.ToList(); // flatten to avoid multiple numerations (not critical, but very annoying)
        foreach (var track in tracks)
        {
            // upon switching sorting and rebuilding the queue - selector breaks, unless values are fixed
            track.IsActive = false;
        }
        
        _unshuffledQueue.Clear();
        _unshuffledQueue.AddRange(tracks);
        
        Queue.Clear();
        if (ShuffleEnabled)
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
    }
    
    public PlayerSession ExportPartialSession()
    {
        return new PlayerSession
        {
            Queue = Queue.Select(x => x.FullPath).ToList(),
            UnshuffledQueue = _unshuffledQueue.Select(x => x.FullPath).ToList(),
            
            ActiveTrackIndex = ActiveTrackIndex,
            ActiveTrackFilePath = ActiveTrack?.FullPath ?? string.Empty,
            ActiveTrackPlaytime = ActiveTrackPlaytime,
            
            PlaybackSpeed = PlaybackSpeed,
            
            ShuffleEnabled = ShuffleEnabled,
            RepeatMode = RepeatMode,
            Muted = Muted,
            
            CurrentVolume = Volume,
            LastVolumeValue = _lastVolumeValue
        };
    }
    
    [RelayCommand]
    private void PlayNow(Track? track)
    {
        if (track != null)
        {
            if (ActiveTrack == track)
            {
                // target matches current -> restart/start playback
                ActiveTrackPlaytime = 0d;
                if (!Playing)
                {
                    Playing = true;
                }
            }
            else
            {
                // because duplicates are allowed - we need to keep track by both object reference and "FullPath"
                var targetTrack = track;
                
                if (Queue.Count == 0)
                {
                    // when queue is empty -> append (directly)
                    Queue.Add(track);
                }
                else
                {
                    // try to find exact reference match
                    var targetIdx = Queue.IndexOf(track);
                    if (targetIdx >= 0)
                    {
                        targetTrack = track;
                    }
                    else
                    {
                        // try to find [first] relative match
                        var relativeMatch = FindInQueue(track);
                        if (relativeMatch != null)
                        {
                            targetTrack = relativeMatch;
                        }
                        else
                        {
                            // nothing was found -> put into queue
                            if (ActiveTrack != null)
                            {
                                // push ActiveTrack forward, insert in its place
                                Queue.Insert(ActiveTrackIndex, track);
                                
                                // then interrupt playback [when playing]
                                if (Playing)
                                {
                                    Playing = !Playing;
                                }
                                
                                // then increment index - because old "active" item is now ahead
                                ActiveTrackIndex++;
                            }
                            else
                            {
                                // append to queue when no ActiveTrack is present
                                Queue.Add(track);
                            }
                        }
                    }
                }
                
                if (TrySetActiveTrack(targetTrack) && !Playing)
                {
                    Playing = true;
                }
            }
        }
    }
    
    [RelayCommand]
    private void AddNext(Track? track)
    {
        if (track != null)
        {
            var match = FindInQueue(track);
            if (ActiveTrack != null)
            {
                // active track is not null, thus queue cannot be empty -> insert as next item
                if (match != null)
                {
                    // insert clone to avoid duplicating IsActive state
                    Queue.Insert(ActiveTrackIndex + 1, new Track(track.FullPath));
                }
                else
                {
                    // otherwise - insert object directly
                    Queue.Insert(ActiveTrackIndex + 1, track);
                }
            }
            else
            {
                if (Queue.Count == 0)
                {
                    // when empty -> append item (directly)
                    Queue.Add(track);
                }
                else
                {
                    // when NOT empty -> insert as first
                    if (match != null)
                    {
                        // insert clone to avoid duplicating IsActive state
                        Queue.Insert(0, new Track(track.FullPath));
                    }
                    else
                    {
                        // otherwise - insert object directly
                        Queue.Insert(0, track);
                    }
                }
            }
        }
    }
    
    [RelayCommand]
    private void AddLast(Track? track)
    {
        if (track != null)
        {
            var match = FindInQueue(track);
            if (match != null)
            {
                // append clone to avoid duplicating IsActive state
                Queue.Add(new Track(track.FullPath));
            }
            else
            {
                // otherwise -> append object directly
                Queue.Add(track);
            }
        }
    }
    
    [RelayCommand]
    private void QueuePlayNow(Track? track)
    {
        if (track != null)
        {
            if (track == ActiveTrack)
            {
                ActiveTrackPlaytime = 0d;
                if (!Playing)
                {
                    Playing = true;
                }
            }
            else
            {
                if (TrySetActiveTrack(track) && !Playing)
                {
                    Playing = true;
                }
            }
        }
    }
    
    [RelayCommand]
    private void QueueSkipItem(Track? track)
    {
        if (track != null)
        {
            var targetIdx = Queue.IndexOf(track);
            if (targetIdx == ActiveTrackIndex)
            {
                if (Queue.Count == 1 
                    || RepeatMode == Repeat.ONE 
                    || (RepeatMode == Repeat.OFF && Queue.Last() == track))
                {
                    Playing = false;
                    Queue.RemoveAt(targetIdx);
                    ActiveTrackIndex = -1;
                }
                else
                {
                    var lastActiveTrackIndex = ActiveTrackIndex;
                    
                    NextTrack();
                    
                    // new active track is ahead (target is behind)
                    if (ActiveTrackIndex > lastActiveTrackIndex)
                    {
                        _sicFuseArmed = true;
                        Queue.RemoveAt(targetIdx);
                        ActiveTrackIndex -= 1;
                        _sicFuseArmed = false;
                    }
                    else
                    {
                        // new active track is behind (target is ahead)
                        // simply remove target item from queue
                        Queue.RemoveAt(targetIdx);
                    }
                }
            }
            else
            {
                // when target is behind active -> simply remove item
                if (targetIdx > ActiveTrackIndex)
                {
                    Queue.RemoveAt(targetIdx);
                }
                else
                {
                    _sicFuseArmed = true;
                    Queue.RemoveAt(targetIdx);
                    ActiveTrackIndex -= 1;
                    _sicFuseArmed = false;
                }
            }
        }
    }
    
    [RelayCommand]
    private void QueueStopAfterThisTrack(Track? track)
    {
        if (track != null)
        {
            var targetIdx = Queue.IndexOf(track);
            // when "target" is within Queue bounds
            // AND "target" is <ahead> or <equal> of current active track
            if (targetIdx >= 0 && targetIdx < Queue.Count - 1
                && targetIdx >= ActiveTrackIndex)
            {
                // then remove all items past "target"
                for (var i = Queue.Count - 1; i > targetIdx; i--)
                {
                    Queue.RemoveAt(i);
                }
            }
        }
    }
    
    [RelayCommand]
    private void QueueOnDoubleClick(Track? track)
    {
        if (track != null)
        {
            SetActiveTrack(track);
        }
    }
    
    private Track? FindInQueue(Track track)
    {
        return Queue.FirstOrDefault(t => t.FullPath == track.FullPath);
    }
    
    private bool TrySetActiveTrack(Track track)
    {
        var index = Queue.IndexOf(track);
        if (index >= 0)
        {
            ActiveTrackIndex = index;
            return true;
        }
        return false;
    }
}