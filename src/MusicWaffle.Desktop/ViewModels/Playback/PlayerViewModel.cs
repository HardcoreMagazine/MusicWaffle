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
        var index = Queue.IndexOf(track);
        if (index >= 0)
        {
            ActiveTrackIndex = index;
            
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
    
    //TODO: high: right-click menu on table item: btn 'play now':
    // similar to double-clicking on table row, but with NO full queue override:
    // when queue is empty: add item to queue, begin playback
    // otherwise (queue is not empty):
    // push "current" item forward (making it NEXT item in queue),
    // set "target" item as "current", set Playing state to "true" (if not already), reset playback time index
    
    //TODO: high: right-click menu on table item: btn 'add next':
    // when queue is empty: add item to queue (do NOT begin playback)
    // otherwise:
    // push "target" to be the NEXT item in queue (duplicates allowed)
    
    //TODO: high: right-click menu on table item: btn 'add last':
    // when queue is empty: add item to queue (do NOT begin playback)
    // otherwise:
    // append "target" to queue (duplicates allowed)
    
    
    //TODO: high: right-click menu on queue item: btn 'play now':
    // <here we must use both "target" track and queue index for precision>
    // identical action to queue item double-click (`QueueOnDoubleClick`)
    
    //TODO: high: right-click menu on queue item: btn 'skip item':
    // <here we must use both "target" track and queue index for precision>
    // when "target" is LAST item on queue -> interrupt playback, then remove "target" from queue, then set active index to -1
    // otherwise -> shift index forward (`NextTrack()`), remove "target" from queue
    
    //TODO: high: right-click menu on queue item: btn 'stop after this item':
    // when "target" is AHEAD or EQUALS to "current": removes all items from queue that come after "target"
    // otherwise ("target" is BEHIND "current") - do nothing
    // [ideally this context menu option is not shown in such cases at all]
    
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
    private void QueueOnDoubleClick(Track? track)
    {
        if (track != null)
        {
            SetActiveTrack(track);
        }
    }
}