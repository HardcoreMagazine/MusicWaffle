using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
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
    //PUBLIC METHOD [INCLUDES 'RelayCommand']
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
    
    public ObservableCollection<Track> Queue { get; }
    
    private List<Track> _unshuffledQueue; // duplicates raw Queue order
    
    private BassAudioPlayer _bassPlayer;
    
    public PlayerViewModel(PlayerSession session)
    {
        //TODO perhaps there is a better way to load these?
        
        Queue = session.Queue;
        _unshuffledQueue = session.UnshuffledQueue;
        ActiveTrackIndex = session.ActiveTrackIndex;
        ActiveTrackPlaytime = session.ActiveTrackPlaytime;
        ShuffleEnabled = session.ShuffleEnabled;
        RepeatMode =  session.RepeatMode;
        PlaybackSpeed = session.PlaybackSpeed;
        Muted = session.Muted;
        Volume = session.CurrentVolume;
        _lastVolumeValue = session.LastVolumeValue;
        
        // _bassPlayer = new BassAudioPlayer();
        
        //TODO load mute, shuffle, repeat, activeTrack, activeTrackName, activeTrackFileInfo, queue - from local DB, last session
        // PROPERTIES ARE TO BE STORED IN A FORM OF CUSTOM SETTING MODEL WITH DEFAULT VALUES AND LOADED ON LAUNCH.
        // ADDITIONALLY: ENABLE CUSTOMIZING WHAT TO SAVE AND WHAT TO NOT SAVE AS A USER SETTING [APP SETTINGS]
        
        //TODO: high: save properties on shutdown to avoid updating DB way too frequent
        // should be made into a method. indirectly relates to DISPOSE method. should fire every time app is closed
        // (not counting sigkill)
        
        Queue.CollectionChanged += (_, _) => { OnPropertyChanged(nameof(QueuePlaytimeRemaining)); };
    }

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

    // public void AddTrack(Track track) //TODO right-click menu on table: btn 'add track'
    // {
    //     Queue.Add(track);
    //     _unshuffledQueue.Add(track);
    // }
    //TODO: add next (insert as next after current)
    //TODO: add *this* album/playlist to queue
    //TODO: add *this* album/playlist to current - AS NEXT (after current)
    
    
    public PlayerSession ExportPartialSession()
    {
        return new PlayerSession
        {
            ActiveTreeNodeFullPath = string.Empty,
            Queue = Queue,
            UnshuffledQueue = _unshuffledQueue,
            ActiveTrackIndex = ActiveTrackIndex,
            ActiveTrackPlaytime = ActiveTrackPlaytime,
            ShuffleEnabled = ShuffleEnabled,
            RepeatMode = RepeatMode,
            PlaybackSpeed = PlaybackSpeed,
            Muted = Muted,
            CurrentVolume = Volume,
            LastVolumeValue = _lastVolumeValue
        };
    }
}