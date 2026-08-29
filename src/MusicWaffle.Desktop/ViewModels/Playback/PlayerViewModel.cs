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
    private double _activeTrackPlaytime = 0d; //TODO .Core?

    [ObservableProperty]
    private string _queuePlaytimeRemaining = "--:--:--"; //TODO .Core? 
    
    public ObservableCollection<Track> Queue { get; private set; } = new();
    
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