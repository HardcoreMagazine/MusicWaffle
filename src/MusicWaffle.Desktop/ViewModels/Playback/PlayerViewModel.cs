using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using MusicWaffle.Desktop.Models;

namespace MusicWaffle.Desktop.ViewModels.Playback;

/// <summary>
/// Manages active playback and queue
/// </summary>
internal partial class PlayerViewModel : ObservableObject
{
    [ObservableProperty]
    private Track? _activeTrack = null;

    [ObservableProperty]
    private string _activeTrackName = "";
    
    [ObservableProperty]
    private string _activeTrackFileInfo = "";
    
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(QueuePlaytimeRemaining))]
    private double _activeTrackPlaytime = 0d;

    public string QueuePlaytimeRemaining
    {
        //TODO this isn't working exactly the way I expected
        get
        {
            if (ActiveTrack == null 
                || Queue.Count == 0 
                || (ActiveTrack != null && Queue.Count == 1 && (int)ActiveTrackPlaytime == (int)ActiveTrack.Duration))
            {
                // when not initialized (null/empty queue)
                // or if (initialized AND last item on queue AND playback has ended)
                return "--:--:--";
                //TODO add validation against "repeat: off, one, playlist"
            }
            else
            {
                return Services.TimeConverterService.DoubleToTimeString(Queue.Sum(t => t.Duration) - ActiveTrackPlaytime);
            }
        }
    }

    public ObservableCollection<Track> Queue { get; private set; } = new();

    public PlayerViewModel()
    {
        Queue.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(QueuePlaytimeRemaining));
        };
    }
    
    public void SetActiveTrack(Track track)
    {
        Dispatcher.UIThread.Post(() =>
        {
            // set current to inactive
            ActiveTrack?.IsActive = false;

            // set incoming to active
            track.IsActive = true;

            // merge incoming and reset playback time
            ActiveTrack = track;
            ActiveTrackPlaytime = 0d;
            
            // update track name
            if (!string.IsNullOrWhiteSpace(ActiveTrack.Artist) && !string.IsNullOrWhiteSpace(ActiveTrack.Title))
            {
                // if Artist && Title are present - use them
                ActiveTrackName = $"{ActiveTrack.Artist} - {ActiveTrack.Title}";
            }
            else
            {
                // otherwise use filename without extension as a name 
                ActiveTrackName = ActiveTrack.Filename.Split(".").First();
            }
            
            // update track info
            ActiveTrackFileInfo = $"{ActiveTrack.Codec}, " +
                                  $"{ActiveTrack.SampleRate}, " +
                                  $"{ActiveTrack.BitrateMode}, " +
                                  $"{ActiveTrack.ChannelMode}, " +
                                  $"{Services.TimeConverterService.DoubleToTimeString(ActiveTrack.Duration)}";
        });
    }

    public void BuildQueue(IEnumerable<Track> tracks, bool shuffleMode)
    {
        //TODO user clicked a file inside main table, build a new queue, but dont forget user settings (e.g. shuffle)
        if (shuffleMode)
        {
            ShuffleQueue(tracks);
        }
        else
        {
            Dispatcher.UIThread.Post(() =>
            {
                Queue.Clear();

                var targetReached = false;
                foreach (var t in tracks)
                {
                    if (!targetReached && ActiveTrack == t)
                    {
                        targetReached = true;
                    }

                    if (targetReached)
                    {
                        Queue.Add(t);
                    }
                }
            });
        }
    }

    public void ShuffleQueue(IEnumerable<Track> tracks)
    {
        // Queue.Clear();
        //TODO use currently playing and randomly mix everything that comes after
    }

    public void UnshuffleQueue(IEnumerable<Track> tracks)
    {
        //TODO use currently playing track to rebuild a straight queue
    }
    
    public void ForwardQueue(Track track)
    {
        if (Queue.Count > 1)
        {
            // rebuild queue; otherwise 'QueuePlaytimeRemaining' won't update
            var newQueue = new ObservableCollection<Track>();

            var targetFound = false;
            foreach (var t in Queue)
            {
                // check if we reached the element user double-clicked on
                if (t == track)
                {
                    targetFound = true;
                }
                
                // if the target was reached
                // -> everything after, including the element itself will be saved
                if (targetFound)
                {
                    newQueue.Add(t);
                }
            }
            
            Queue = newQueue;
        }
        else
        {
            // if last element in queue -> restart playback instead
            ActiveTrackPlaytime = 0d;
        }
    }
}