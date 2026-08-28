using System.Collections.Generic;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using MusicWaffle.Desktop.Models;

namespace MusicWaffle.Desktop.ViewModels.Playback;

/// <summary>
/// Manages active playback and queue
/// </summary>
internal partial class PlayerViewModel : ObservableObject
{
    //TODO this module still remains largely not connected
    
    public Track? ActiveTrack { get; private set; }
    public double ActiveTrackPlaytime { get; private set; }

    public ObservableCollection<Track> Queue { get; private set; } = new();
    public string QueuePlaytimeRemaining { get; private set; } = "--:--:--";

    public void SetActiveTrack(Track track)
    {
        // set currently playing to 'inactive' state
        if (ActiveTrack != null)
        {
            // set current to inactive
            ActiveTrack.IsActive = false;
            
            // set incoming to active
            track.IsActive = true;
            
            // merge incoming and reset playback time
            ActiveTrack = track;
            ActiveTrackPlaytime = 0d;

            //TODO:
            // BuildQueue(TrackList.ActiveAlbum.....indexes...ActiveTrack.....);
        }
    }

    public void BuildQueue(IEnumerable<Track> tracks)
    {
        //TODO user clicked a file inside main table, build a new queue, but dont forget user settings (e.g. shuffle)
    }

    public void ShuffleQueue(IEnumerable<Track> tracks)
    {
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